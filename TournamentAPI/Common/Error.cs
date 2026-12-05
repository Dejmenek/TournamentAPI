using System.Collections.ObjectModel;

namespace TournamentAPI.Common;

public record Error
{
    public static readonly Error None = new(string.Empty, string.Empty);

    public static readonly Error NullValue = new("Error.NullValue", "A null value was provided.");

    public Error(string code, string message, IReadOnlyDictionary<string, object?>? extensions = null)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(message);

        Code = code;
        Message = message;
        Extensions = new ReadOnlyDictionary<string, object?>(
            extensions is null
                ? []
                : new Dictionary<string, object?>(extensions));
    }

    public string Code { get; }

    public string Message { get; }

    public IReadOnlyDictionary<string, object?> Extensions { get; }

    public virtual bool Equals(Error? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (EqualityContract != other.EqualityContract) return false;
        if (Code != other.Code || Message != other.Message) return false;
        if (Extensions.Count != other.Extensions.Count) return false;

        foreach (var (key, value) in Extensions)
        {
            if (!other.Extensions.TryGetValue(key, out var otherValue) || !Equals(value, otherValue))
            {
                return false;
            }
        }

        return true;
    }

    public override int GetHashCode()
    {
        var extensionsHash = 0;
        foreach (var (key, value) in Extensions)
        {
            extensionsHash ^= HashCode.Combine(key, value);
        }

        return HashCode.Combine(EqualityContract, Code, Message, extensionsHash);
    }
}
