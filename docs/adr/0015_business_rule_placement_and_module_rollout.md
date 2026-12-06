# Title
Business Rule Placement and Per-Module Refactor Rollout

# Date
04/11/2026

## Status
Accepted

## Context
The mutation classes keep growing, and most of the growth is business rules. `TournamentMutations`
has 40 `TryReportError` calls in 444 lines, `MatchMutations` 19 in 260, `BracketMutations` 13 in 132.
Three problems show up:

- Validation ladders. Each mutation runs 8 to 12 `if (TryReportError(...)) return null;` blocks. The
  checks are already small static functions, so the length is repetition, not hidden logic.
- Duplicated state changes. `Play`, `CorrectMatchResult` and `WithdrawParticipant` each set
  `WinnerId`, scores and `Status` by hand. `Play` and `CorrectMatchResult` also share the same seven
  result validations and the same "snapshot previous state, apply correction, sync completion, save"
  tail. `ApplyCorrectionAsync` takes eight parameters because the caller copies six "previous" values.
  The completion strategy lookup (`completionStrategies.Single(...)`) is repeated three times.
- `UpdateTournament` handles seven concerns (name, date, capacity, terms, prizes, status, payout
  check) in one resolver.

Entities are mutable classes with public setters, and they double as GraphQL output types. HotChocolate
exposes public methods on them as fields unless they carry `[GraphQLIgnore]`. Validation currently
returns `IError?`, a HotChocolate type, and business flow never throws. Nothing stops a code path
that skips a validation from saving an invalid match, because the entity accepts any value.

## Considered Options

### For where business rules live
1. Rich domain model: all rules become methods on the entities
   - Pros: Invariants sit next to the data and can't be skipped by a new mutation or job. Unit tests
     need no DbContext or GraphQL context.
   - Cons: Many rules need data from outside the entity: the owner's payout account status,
     participant counts, bracket existence, the clock. Forcing those in means injecting services into
     entities or loading more data. It touches every setter, EF configuration and seeder.
2. One application service per use case
   - Pros: Takes orchestration out of the resolver. Mostly moving code, so low risk.
   - Cons: The model stays anemic and the rules stay procedural. `Play` and `CorrectMatchResult`
     differ in preconditions, version token, replay handling, concurrency handling and metrics, so
     one shared service needs flags, which moves the branching without removing it. Services tend to
     become the next long mutation.
3. Keep everything and only shorten the ladders with a validation runner
   - Pros: Very cheap, fully compatible with the current pattern.
   - Cons: Cosmetic. The duplicated state changes stay duplicated, and nothing protects the entity.
4. Hybrid: domain methods for entity-local rules, static validations for the rest, existing services
   for shared steps (chosen)
   - Pros: Removes the triple duplication of state changes and puts the entity's own rules in one
     place, without moving checks that need outside data onto an entity. No new service classes
     unless a real need shows up.
   - Cons: Rules end up in two places (entity methods and static validations), so the boundary needs
     a clear rule. Public methods on entities need `[GraphQLIgnore]`, which is easy to forget.
     Existing validation tests for the moved rules move to unit tests on the entity.

### For how domain methods report failure
1. Return `IError?` like the static validations
   - Pros: No new type, and the mutation reports the result as is.
   - Cons: Ties the domain to HotChocolate. Gives no way to return a value, such as the previous
     state, together with success. Can't tell a client mistake from a bug.
2. Throw exceptions for every failure
   - Pros: A failed rule can never be ignored. No new type.
   - Cons: Breaks the rule that business flow doesn't throw. Mutations need try/catch around every
     call, and ordinary client mistakes become exceptions.
3. A `Result` for expected failures, and a domain exception for invariant breaches (chosen)
   - Pros: Matches the existing line between business outcomes and bugs. Clients still get errors
     as values, and the entity can't be left in an invalid state, because breaching an invariant
     throws before anything is saved. The domain has no GraphQL dependency, because `Error` is a
     plain record and the mutation maps it to `IError`. A `Result<T>` carries the previous-state
     snapshot on success.
   - Cons: Introduces a new type and a mapping step from `Result` to `IError`. The line between
     "expected failure" and "invariant breach" needs a rule and discipline, or the two drift into
     each other.

## Decision
We use the hybrid for rule placement, and a `Result` plus a domain exception for failure reporting.

### Where rules live
- Domain methods hold state changes and the rules that need only the entity itself, for example
  `Match.RecordResult` and `Match.Forfeit`. They re-check their own invariants and don't trust that a
  validation ran first. Public methods on entities carry `[GraphQLIgnore]`, and a unit test reflects
  over the entity types and fails if a public method lacks it.
- `RecordResult(winnerId, player1Score, player2Score)` holds only the result-shape rules: non-negative
  scores, a draw has equal scores, the winner is a participant, and the winner has the higher score.
  Each mutation keeps its own status precondition as a static validation (`Play` requires the match
  not played, `CorrectMatchResult` requires it not scheduled and not `NeedsReplay`), so the method
  needs no mode flag. The four result-shape checks exist only in `RecordResult`. The matching static
  validations are deleted and their tests move to unit tests on `Match`.
- `RecordResult` returns a `Result<MatchSnapshot>`, where `MatchSnapshot` is a record of the previous
  state. It replaces the six "previous" locals and shortens the `ApplyCorrectionAsync` signature.
- `Forfeit(participantId)` makes the opponent the winner and sets `Status = Played`, and leaves the
  scores at 0-0. A 0-0 match with a winner can therefore only come from a forfeit, so no new column
  is needed. It throws the domain exception if the participant isn't in the match or there is no
  opponent, because `WithdrawParticipant` only passes matches the participant is in.
- The cascade in `MatchCorrectionService.PropagateAsync` also writes `Player1Id`, `Player2Id`,
  `WinnerId` and `Status` on downstream matches. These steps become `Match` methods too (for example
  `ReplaceParticipant` and `MarkNeedsReplay`), so `Match` is the only place state transitions happen.
  This is a later step of the Matches module, not part of its first change.
- Domain methods that depend on time take `now` as a parameter, so the clock doesn't keep a rule out
  of the entity. `Tournament.ChangeStatus(target, now)` holds the status model: the reopen rules,
  "completed can't be set by hand" and the prize-pool gating. `UpdateTournament` uses it.
  `Tournament.Enroll(userId)` builds the entry and its slot number.
  `TournamentAutoCloseJob` stays on `ExecuteUpdateAsync` as a documented bypass, because a
  single bulk UPDATE is the point of the job. A test checks that it only moves `Open` to `Closed`.
  The second documented bypass is the refresh-token reuse response in `UserAuthService`, which
  revokes every active token of the user with one `ExecuteUpdateAsync`. Loading and saving the
  tokens one by one could hit a concurrency conflict with a rotation or logout running at the
  same time, and the bulk UPDATE also revokes a token that such a rotation has just committed.
  `RefreshToken` has no domain methods, so no rule is skipped.
  The guarantee that an entity can't be left invalid therefore covers every change that goes
  through the entity. `CreateTournament` uses the same `Tournament.EnsureNotSetToCompleted` and
  `EnsureCanOpen` methods, so each rule has one definition for create and update.
  Known gap: `UpdateTournament` applies the status change before its payout check. If that check
  fails, the tracked entity stays changed in memory. Nothing is saved, so no data is affected.
  Splitting the change into a validate step and an apply step would close the gap. That split
  is deferred.
- Static validations (`IError?`, composed through `TryReportError`) keep every check that needs a
  query or another entity, and the order-dependent preconditions of each mutation.
  `ValidateDrawAllowedForFormat` stays static and runs before `RecordResult`: the rule belongs to the
  tournament, not the match, even though the format is reachable through `Bracket.Tournament`.
- Shared steps go into an existing service where one exists. The "apply correction, then sync
  completion" tail moves into `MatchCorrectionService`. The tournament prologue (load the
  tournament, check it exists, check the caller owns it) repeats in eight or more mutations across
  Tournaments, Participants and Brackets, so it becomes one shared `TournamentGuards` helper in
  `Tournaments/`. The match prologue (load match, check owner, check tournament closed) becomes a
  `private static` helper in `MatchMutations`. A small `BracketStrategyResolver` with
  `CompletionFor(format)` and `GenerationFor(format)` replaces the four
  `Single(s => s.Format == ...)` lookups. `JoinTournament` and `AddParticipant` share their
  `DbUpdateException` mapping (slot index violation to `TournamentFull`, anything else to
  `UserAlreadyParticipant`) in `ParticipantsService`; each keeps its own preconditions and metrics.
  Long mutations such as `UpdateTournament` are split per concern into private methods or
  partial-class files.
- No service per mutation. A new service class needs one of: several dependencies or its own queries
  beyond loading the entity, a second entry point (a Hangfire job or another mutation), or its own
  transaction or concurrency handling.

### How failures are reported
- A small `Result` and `Result<T>` pair, kept in a shared location outside the feature folders,
  covers failures a client can cause, such as a winner who isn't a participant or negative scores. A
  result is either a success or a failure that carries an `Error` (code, message, extensions). The
  extensions are the values clients read today, such as `MatchId`, `WinnerId` and the scores. The
  mapping to `IError` copies them, so responses don't change. The `MatchErrors` factories for the four
  moved errors (`InvalidMatchWinner`, `NegativeScore`, `WinnerScoreMismatch`,
  `DrawRequiresEqualScores`) return `Error`, so messages and codes keep one definition. The other
  `MatchErrors` factories stay `IError`. `Error` is a
  record, with `Error.None` for success and `Error.NullValue` for a missing value. The constructor
  throws `ArgumentException` for an inconsistent state (a success with an error, or a failure
  without one), and reading `Value` on a failed `Result<T>` throws `InvalidOperationException`. Both
  are programmer errors, in line with the exception rule below. `Result<T>` converts implicitly from
  a value, and a null becomes a failure with `Error.NullValue`. Each `Error` reuses the existing
  error codes, so clients see the same codes as before.
- `Error` is a non-sealed record, so a `ValidationError` that carries several errors, or an error
  type for mapping, can be added later. Both were first left out of scope, because every mutation
  still reports only its first failure. `ValidationError` was added anyway in the first change:
  it holds a list of errors under the code `Validation.Failed`, and the `IError` mapping reports
  each inner error as its own GraphQL error. No mutation uses it yet. An error type enum is still
  not planned, because clients read the error code and nothing else would use it.
- A domain exception covers states no valid flow produces, such as forfeiting a match the
  participant isn't in, or a status change the status model doesn't allow. It means a caller skipped
  a rule or a bug exists, and it stops the entity from being saved in a corrupt state. Mutations
  never catch it. The existing `UnhandledExceptionErrorFilter` already logs it at error level and
  returns the code `UNHANDLED_EXCEPTION`, so it gets no code of its own.
- The mutation maps a failed `Result` to `IError` in one place, with an extension next to
  `TryReportError`, so the domain never references HotChocolate. The extension reports the error and
  returns `true`, so mutations keep the same `if (...) return null;` shape.
- The rule for choosing: if a client can trigger it by sending the wrong input, it's a `Result`. If
  only a bug can trigger it, it's an exception.

### Rollout
The refactor goes module by module:

| Order | Module | Scope |
|---|---|---|
| 1 | Matches | `Match.RecordResult`, `Match.Forfeit`, `MatchSnapshot`, `Result`, `Result<T>` and `Error`, domain exception, shared tail in `MatchCorrectionService`, match prologue helper, `BracketStrategyResolver`, `[GraphQLIgnore]` reflection test. Then the cascade steps as `Match` methods |
| 2 | Tournaments | `TournamentGuards`, split `UpdateTournament`, `Tournament.ChangeStatus`, one `PrizePoolStatusFor` and `ReplacePrizes` on the entity, use `Match.Forfeit` in `WithdrawParticipant`, auto-close job test, other tournament rules as domain methods taking `now` where they fit |
| 3 | Participants | `Tournament.Enroll`, shared `DbUpdateException` mapping in `ParticipantsService`, used by `JoinTournament` and `AddParticipant` |
| 4 | Brackets | Use `TournamentGuards` and `BracketStrategyResolver`. No other change planned, because the ladders are already one-line checks |
| 5 | Users | `UserAuthService` for login, refresh and logout. It meets two of the service criteria above: several dependencies with its own queries, and its own concurrency handling. Cookie handling stays in the resolvers, and `RegisterUser` and `UpdateEmailVisibility` stay as they are |
| - | Payments | No change planned. The logic is mostly Stripe calls |

Each change must leave the exported GraphQL schema and error codes unchanged (an empty
`schema.graphql` diff is part of the check), keep the order in which errors are reported, and pass the
unit and integration tests. There is one deliberate exception to the order: in `CorrectMatchResult`
the version token is decoded before `RecordResult` runs, so a malformed token is reported before a
bad score. Anything that does change the schema follows the Definition of Done (Postman collection)
as usual. In the Matches change, `CLAUDE.md` gets three edits and one addition. Entity-local rules
return `Result` or `Result<T>`, rules that need outside data stay `IError?`, and exceptions are only
for invariant breaches a client can't trigger. The addition says public entity methods need
`[GraphQLIgnore]`.

## Related ADRs
- ADR #0006 Match Result Correction and Concurrency: introduced the `Match` status model and the
  correction service. This refactor keeps its behaviour and moves the call sites, so the cascade,
  audit and concurrency guards are untouched.
