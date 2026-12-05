namespace TournamentAPI.Common;

public record ValidationError : Error
{
    public const string ErrorCode = "Validation.Failed";

    public ValidationError(IReadOnlyList<Error> errors)
        : base(ErrorCode, "One or more validation errors occurred.")
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Count == 0)
        {
            throw new ArgumentException("A validation error needs at least one error.", nameof(errors));
        }

        if (errors.Any(error => error is null))
        {
            throw new ArgumentException("A validation error cannot contain a null error.", nameof(errors));
        }

        Errors = errors.ToArray();
    }

    public IReadOnlyList<Error> Errors { get; }

    public IEnumerable<Error> Flatten()
    {
        foreach (var error in Errors)
        {
            if (error is ValidationError nested)
            {
                foreach (var inner in nested.Flatten())
                {
                    yield return inner;
                }
            }
            else
            {
                yield return error;
            }
        }
    }

    public virtual bool Equals(ValidationError? other) =>
        other is not null && base.Equals(other) && Errors.SequenceEqual(other.Errors);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(base.GetHashCode());
        foreach (var error in Errors)
        {
            hash.Add(error);
        }

        return hash.ToHashCode();
    }
}
