using TournamentAPI.Common;
using TournamentAPI.Data.Models;

namespace TournamentAPI.Payments;

public static class PaymentValidations
{
    private static readonly HashSet<string> PayoutCountries = new(StringComparer.Ordinal)
    {
        "AT", "BE", "BG", "CY", "CZ", "DE", "DK", "EE", "ES", "FI", "FR", "GR", "HR", "HU",
        "IE", "IT", "LT", "LU", "LV", "MT", "NL", "PL", "PT", "RO", "SE", "SI", "SK",
        "IS", "LI", "NO"
    };

    public static Result ValidatePayoutCountry(string country)
        => PayoutCountries.Contains(country)
            ? Result.Success()
            : Result.Failure(PaymentErrors.UnsupportedPayoutCountry(country));

    public static Result ValidateTournamentDoesNotRequireCheckout(int tournamentId, long entryFeeAmount)
        => entryFeeAmount > 0
            ? Result.Failure(PaymentErrors.PaidTournamentRequiresCheckout(tournamentId))
            : Result.Success();

    public static Result ValidatePrizePoolFundable(Tournament tournament, DateTime now)
        => tournament.Status == TournamentStatus.Closed
           && tournament.StartDate > now
           && tournament.PrizePoolStatus == PrizePoolStatus.Unfunded
            ? Result.Success()
            : Result.Failure(PaymentErrors.PrizePoolNotFundable(tournament.Id));

    public static Result ValidatePayoutAccountEnabledForPaidTournament(int ownerId, long entryFeeAmount, PayoutAccountStatus payoutAccountStatus)
        => entryFeeAmount > 0 && payoutAccountStatus != PayoutAccountStatus.Enabled
            ? Result.Failure(PaymentErrors.PayoutAccountNotEnabled(ownerId))
            : Result.Success();
}
