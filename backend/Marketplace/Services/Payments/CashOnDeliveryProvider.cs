using Marketplace.Domain;

namespace Marketplace.Services.Payments;

/// <summary>
/// Cash collected by the seller when the parcel is handed over.
/// </summary>
/// <remarks>
/// <para>A real payment method, not a bypass. Its payment row stays
/// <see cref="PaymentStatus.Pending"/> from checkout until delivery, and reaches
/// <see cref="PaymentStatus.Succeeded"/> only when the seller confirms the cash was collected -
/// which is what <see cref="VerifyAsync"/> is asked about and what it refuses without.</para>
///
/// <para>The stock is held from the moment the order is created, as with any other method, so a
/// cash order that a seller never accepts is expired by the same sweep on a much longer window.</para>
/// </remarks>
public sealed class CashOnDeliveryProvider : IPaymentProvider
{
    /// <summary>The evidence <see cref="VerifyAsync"/> requires: proof the seller collected.</summary>
    public const string DeliveryConfirmedEvidence = "delivery-confirmed";

    public string Key => "cod";

    public PaymentMethod Method => PaymentMethod.CashOnDelivery;

    /// <summary>
    /// Nothing to begin. There is no third party and nowhere to send the buyer; the payment
    /// simply waits for the parcel.
    /// </summary>
    public Task<PaymentInitiation> InitiateAsync(
        Payment payment, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new PaymentInitiation(
            RequiresRedirect: false,
            RedirectUrl: null,
            ProviderReference: null));
    }

    /// <summary>
    /// Confirms only when the caller presents proof of collection.
    /// </summary>
    /// <remarks>
    /// The service passes <see cref="DeliveryConfirmedEvidence"/> when, and only when, the order
    /// has been marked delivered by its seller. Anything else - including a null - is not
    /// confirmation, so a cash payment cannot become Succeeded merely because someone asked.
    /// </remarks>
    public Task<PaymentVerification> VerifyAsync(
        Payment payment, string? evidence, CancellationToken cancellationToken = default)
    {
        if (string.Equals(evidence, DeliveryConfirmedEvidence, StringComparison.Ordinal))
        {
            return Task.FromResult(new PaymentVerification(
                Confirmed: true,
                ProviderReference: null,
                FailureReason: null,
                RawPayload: null));
        }

        return Task.FromResult(new PaymentVerification(
            Confirmed: false,
            ProviderReference: null,
            FailureReason: "Cash on delivery is confirmed when the seller records the delivery.",
            RawPayload: null));
    }
}
