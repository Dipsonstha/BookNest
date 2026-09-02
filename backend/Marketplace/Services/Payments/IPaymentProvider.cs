using Marketplace.Domain;

namespace Marketplace.Services.Payments;

/// <summary>What a provider says when a payment is handed to it.</summary>
/// <param name="RequiresRedirect">
/// True when the buyer must be sent somewhere to complete payment. Cash on delivery does not.
/// </param>
/// <param name="RedirectUrl">Where to send the buyer, when <paramref name="RequiresRedirect"/>.</param>
/// <param name="ProviderReference">The provider's own identifier for the attempt, if it issues one.</param>
public sealed record PaymentInitiation(
    bool RequiresRedirect,
    string? RedirectUrl,
    string? ProviderReference);

/// <summary>The outcome of asking a provider whether a payment really happened.</summary>
/// <param name="Confirmed">
/// True only when the provider affirmatively confirmed the transaction. This is the value that
/// <see cref="PaymentStateMachine"/> requires before a payment may reach
/// <see cref="PaymentStatus.Succeeded"/>, so a provider that cannot verify must return false.
/// </param>
public sealed record PaymentVerification(
    bool Confirmed,
    string? ProviderReference,
    string? FailureReason,
    string? RawPayload);

/// <summary>
/// A way of taking money. Implementations are provider-specific; nothing above this interface is.
/// </summary>
/// <remarks>
/// <para>Deliberately three members. The abstraction exists because V1 genuinely has two methods
/// — cash on delivery now, Khalti later — and the checkout service must not learn what Khalti
/// is. It is not a plugin framework, and it gains nothing else until a second provider exists.</para>
///
/// <para><b>Confirmation is not the provider's decision to skip.</b> A payment reaches
/// <see cref="PaymentStatus.Succeeded"/> only through a transition that
/// <see cref="PaymentStateMachine"/> marks as requiring confirmation, and the service passes it
/// the <see cref="PaymentVerification.Confirmed"/> flag this interface returned. A provider that
/// wanted to fake success would have to say so explicitly, and the state machine's tests assert
/// the rule from every starting state.</para>
/// </remarks>
public interface IPaymentProvider
{
    /// <summary>Stable key stored in <c>MktPayment.Provider</c>, e.g. <c>cod</c>.</summary>
    string Key { get; }

    /// <summary>The method this provider serves.</summary>
    PaymentMethod Method { get; }

    /// <summary>
    /// Begins payment. Called <b>after</b> the checkout transaction has committed - never inside
    /// it, because this may be a network call to another company's server and holding row locks
    /// across it would block every other buyer of those listings.
    /// </summary>
    Task<PaymentInitiation> InitiateAsync(Payment payment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the provider whether the payment completed. <paramref name="evidence"/> is whatever
    /// the callback carried - a token, a reference - and is opaque here.
    /// </summary>
    Task<PaymentVerification> VerifyAsync(
        Payment payment, string? evidence, CancellationToken cancellationToken = default);
}

/// <summary>Resolves the provider for a payment method.</summary>
public interface IPaymentProviderRegistry
{
    /// <exception cref="PaymentProviderException">No provider serves that method.</exception>
    IPaymentProvider For(PaymentMethod method);

    bool Supports(PaymentMethod method);
}

/// <inheritdoc />
public sealed class PaymentProviderRegistry : IPaymentProviderRegistry
{
    private readonly IReadOnlyDictionary<PaymentMethod, IPaymentProvider> providers;

    public PaymentProviderRegistry(IEnumerable<IPaymentProvider> providers)
    {
        this.providers = providers.ToDictionary(p => p.Method);
    }

    public bool Supports(PaymentMethod method) => providers.ContainsKey(method);

    public IPaymentProvider For(PaymentMethod method) =>
        providers.TryGetValue(method, out var provider)
            ? provider
            // Not a validation error: the method is a legitimate value, there is simply no
            // implementation yet. Surfaces as 503, and checkout stops before taking anything.
            : throw new PaymentProviderException(
                $"{method} is not available yet.",
                "payment_method_unavailable");
}
