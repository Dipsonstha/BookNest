namespace BookNest.Domain.Common;

/// <summary>
/// Base for every error the domain raises deliberately. The API's exception handler maps
/// these onto HTTP status codes, so throwing one is how domain code reports a refusal
/// without knowing anything about HTTP.
/// </summary>
/// <remarks>
/// Anything that is <em>not</em> a <see cref="DomainException"/> is a bug: it is logged at
/// error level and reported as 500 with no detail leaked to the caller.
/// </remarks>
public abstract class DomainException : Exception
{
    protected DomainException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }

    /// <summary>Short stable code for the client to branch on, e.g. <c>listing_not_found</c>.</summary>
    public abstract string ErrorCode { get; }
}

/// <summary>The requested resource does not exist, or the caller may not know that it does.</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string resource, object key)
        : base($"{resource} '{key}' was not found.")
    {
        Resource = resource;
    }

    public string Resource { get; }

    public override string ErrorCode => "not_found";
}

/// <summary>
/// The request is well formed but conflicts with the current state — an illegal order
/// transition, a duplicate email, a listing already sold.
/// </summary>
public sealed class ConflictException : DomainException
{
    public ConflictException(string message, string errorCode = "conflict")
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public override string ErrorCode { get; }
}

/// <summary>The caller is authenticated but not allowed to act on this particular resource.</summary>
public sealed class ForbiddenException : DomainException
{
    public ForbiddenException(string message = "You do not have access to this resource.")
        : base(message)
    {
    }

    public override string ErrorCode => "forbidden";
}

/// <summary>A business rule rejected the input. Field-level input validation is handled separately.</summary>
public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message, string errorCode = "business_rule_violated")
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public override string ErrorCode { get; }
}
