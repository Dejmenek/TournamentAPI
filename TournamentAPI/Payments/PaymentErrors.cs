using TournamentAPI.Common;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.Payments;

public static class PaymentErrors
{
    public static Error UnsupportedPayoutCountry(string country) =>
        new(
            PaymentErrorCodes.UnsupportedPayoutCountry,
            "Payout accounts can only be created in an EU or EEA country.",
            new Dictionary<string, object?> { ["Country"] = country });

    public static Error StripeRequestFailed() =>
        new(
            PaymentErrorCodes.StripeRequestFailed,
            "The payment provider could not complete the request. Please try again later.");

    public static Error PayoutAccountSaveFailed() =>
        new(
            PaymentErrorCodes.PayoutAccountSaveFailed,
            "The payout account was created but could not be saved. Please try again.");

    public static Error PaidTournamentRequiresCheckout(int tournamentId) =>
        new(
            PaymentErrorCodes.PaidTournamentRequiresCheckout,
            "This tournament has an entry fee, so entries must be paid through checkout.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error PrizePoolNotFundable(int tournamentId) =>
        new(
            PaymentErrorCodes.PrizePoolNotFundable,
            "The prize pool can only be funded while the tournament is closed, has not started, and its pool is unfunded.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error PayoutAccountNotEnabled(int ownerId) =>
        new(
            PaymentErrorCodes.PayoutAccountNotEnabled,
            "The tournament owner's payout account must be enabled before a tournament with an entry fee can open.",
            new Dictionary<string, object?> { ["OwnerId"] = ownerId });
}
