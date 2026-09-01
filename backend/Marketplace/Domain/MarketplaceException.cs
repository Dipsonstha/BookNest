namespace Marketplace.Domain;

/// <summary>
/// Base for every error the marketplace raises deliberately. The API's exception handler maps
/// these onto HTTP status codes, so domain code can refuse a request without knowing anything
/// about HTTP.
/// </summary>
/// <remarks>
/// Anything that is <em>not</em> a <see cref="MarketplaceException"/> is a bug: it is logged in
/// full and reported as 500 with no internal detail leaked to the caller.
/// </remarks>
public abstract class MarketplaceException : Exception
{
    protected MarketplaceException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }

    /// <summary>Stable code for a client to branch on, e.g. <c>listing_not_purchasable</c>.</summary>
    public abstract string ErrorCode { get; }
}

/// <summary>The resource does not exist, or the caller may not know that it does. Maps to 404.</summary>
public sealed class NotFoundException : MarketplaceException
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
/// The request conflicts with current state — an illegal status transition, a listing already
/// sold, a duplicate email. Maps to 409.
/// </summary>
public sealed class ConflictException : MarketplaceException
{
    public ConflictException(string message, string errorCode = "conflict")
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public override string ErrorCode { get; }
}

/// <summary>
/// The caller is authenticated but does not own, or may not act on, this resource. Maps to 403.
/// </summary>
/// <remarks>
/// This is the exception behind every ownership check. A seller editing another seller's
/// listing lands here, which the legacy PHP endpoints never did — <c>deleteBook.php</c> would
/// delete anything for anyone.
/// </remarks>
public sealed class ForbiddenException : MarketplaceException
{
    public ForbiddenException(string message = "You do not have access to this resource.")
        : base(message)
    {
    }

    public override string ErrorCode => "forbidden";
}

/// <summary>A business rule rejected an otherwise well-formed request. Maps to 422.</summary>
public sealed class BusinessRuleException : MarketplaceException
{
    public BusinessRuleException(string message, string errorCode = "business_rule_violated")
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public override string ErrorCode { get; }
}

/// <summary>
/// A payment provider is not configured or not reachable. Maps to 503.
/// </summary>
/// <remarks>
/// Thrown when, for example, Khalti credentials are absent. Checkout fails loudly rather than
/// recording a payment that never happened.
/// </remarks>
public sealed class PaymentProviderException : MarketplaceException
{
    public PaymentProviderException(string message, string errorCode = "payment_provider_unavailable")
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public override string ErrorCode { get; }
}
