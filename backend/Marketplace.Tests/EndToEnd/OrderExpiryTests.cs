using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Marketplace.Api;
using Marketplace.Api.Dtos;
using Marketplace.Data;
using Marketplace.Domain;
using Marketplace.Services;
using Marketplace.Services.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Marketplace.Tests.EndToEnd;

/// <summary>
/// The expiry sweep, run directly against the real database.
/// </summary>
/// <remarks>
/// The sweep is a plain service rather than a background job precisely so it can be driven from
/// a test like this. Orders are created through the API so they are realistic, then backdated
/// with SQL so the test does not have to wait fifteen minutes.
/// </remarks>
[Collection("api pipeline")]
public class OrderExpiryTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ApiPipelineFixture site;

    public OrderExpiryTests(ApiPipelineFixture site)
    {
        this.site = site;
        site.RequireSite();
    }

    private MarketplaceDbContext NewContext() =>
        new(new DbContextOptionsBuilder<MarketplaceDbContext>()
            .UseSqlServer(site.ConnectionString)
            .Options);

    private OrderExpiryService NewSweeper(MarketplaceDbContext db, CheckoutOptions? options = null) =>
        new(db,
            Options.Create(new MarketplaceApiOptions { Checkout = options ?? new CheckoutOptions() }),
            NullLogger<OrderExpiryService>.Instance);

    // ---- setup helpers -------------------------------------------------------------

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, string? token, object? body = null, string? key = null)
    {
        var message = site.Get(path, token);
        message.Method = method;

        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        if (key is not null)
        {
            message.Headers.Add("Idempotency-Key", key);
        }

        return await site.Client.SendAsync(message);
    }

    private async Task<long> AddressForAsync(string token)
    {
        var response = await SendAsync(HttpMethod.Post, "api/addresses", token, new SaveAddressRequest
        {
            RecipientName = "Expiry Buyer",
            PhoneNumber = "9800000000",
            AddressLine1 = "1 Expiry Road",
            City = "Kathmandu",
        });

        return JsonSerializer.Deserialize<AddressDto>(await response.Content.ReadAsStringAsync(), Json)!.Id;
    }

    private async Task<ListingDetailDto> PublishedListingAsync(string sellerToken, int quantity)
    {
        var books = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>("api/books?pageSize=1", Json);

        var created = await SendAsync(HttpMethod.Post, "api/listings", sellerToken, new CreateListingRequest
        {
            BookId = books!.Items[0].Id,
            Condition = BookCondition.Good,
            Price = 250m,
            QuantityAvailable = quantity,
        });

        var listing = JsonSerializer.Deserialize<ListingDetailDto>(
            await created.Content.ReadAsStringAsync(), Json)!;

        await SendAsync(HttpMethod.Post, $"api/listings/{listing.Id}/submit", sellerToken);
        await SendAsync(HttpMethod.Post, $"api/listings/{listing.Id}/moderate", site.Token(role: "Moderator"),
            new ModerateListingRequest { Decision = ModerationDecision.Approved });

        return (await site.Client.GetFromJsonAsync<ListingDetailDto>($"api/listings/{listing.Id}", Json))!;
    }

    private async Task<(Guid OrderId, Guid ListingId)> PendingOrderAsync(
        PaymentMethod method, int listingQuantity = 3, int buyQuantity = 1)
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, listingQuantity);
        var addressId = await AddressForAsync(buyer);

        // Always checked out as cash on delivery, because that is the only provider registered -
        // Khalti is a later step and the registry correctly refuses it. Where a test needs an
        // *online* order to exercise the short window, the stored method is changed afterwards.
        // What is under test is the sweep's choice of window, which it makes by reading this
        // column; no provider is involved in expiry at all.
        var response = await SendAsync(HttpMethod.Post, "api/checkout", buyer, new CheckoutRequest
        {
            Items = [new CheckoutItemRequest { ListingId = listing.Id, Quantity = buyQuantity }],
            AddressId = addressId,
            PaymentMethod = PaymentMethod.CashOnDelivery,
        }, Guid.NewGuid().ToString());

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, body);

        var result = JsonSerializer.Deserialize<CheckoutResultDto>(body, Json)!;
        var orderId = result.Orders[0].Id;

        if (method != PaymentMethod.CashOnDelivery)
        {
            await SetPaymentMethodAsync(orderId, method);
        }

        return (orderId, listing.Id);
    }

    /// <summary>Changes an order's stored payment method, so the online window can be tested.</summary>
    private async Task SetPaymentMethodAsync(Guid orderPublicId, PaymentMethod method)
    {
        await using var db = NewContext();

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE MktOrder SET PaymentMethod = {(byte)method} WHERE PublicId = {orderPublicId}");
    }

    private async Task BackdateAsync(Guid orderPublicId, TimeSpan age)
    {
        await using var db = NewContext();

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE MktOrder SET PlacedAt = DATEADD(second, {-(int)age.TotalSeconds}, SYSUTCDATETIME()) WHERE PublicId = {orderPublicId}");
    }

    private async Task<int> StockAsync(Guid listingPublicId)
    {
        await using var db = NewContext();

        return await db.Listings.AsNoTracking()
            .Where(l => l.PublicId == listingPublicId)
            .Select(l => l.QuantityAvailable)
            .FirstAsync();
    }

    private async Task<OrderStatus> StatusAsync(Guid orderPublicId)
    {
        await using var db = NewContext();

        return await db.Orders.AsNoTracking()
            .Where(o => o.PublicId == orderPublicId)
            .Select(o => o.Status)
            .FirstAsync();
    }

    // ---- the sweep -----------------------------------------------------------------

    [Fact]
    public async Task An_unpaid_online_order_past_its_window_is_expired_and_its_stock_returned()
    {
        var (orderId, listingId) = await PendingOrderAsync(PaymentMethod.Khalti, listingQuantity: 3, buyQuantity: 2);

        Assert.Equal(1, await StockAsync(listingId));

        await BackdateAsync(orderId, TimeSpan.FromMinutes(30));

        await using var db = NewContext();
        var result = await NewSweeper(db).SweepAsync();

        Assert.True(result.OrdersExpired >= 1);
        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(orderId));
        Assert.Equal(3, await StockAsync(listingId));
    }

    [Fact]
    public async Task A_fresh_online_order_is_left_alone()
    {
        var (orderId, listingId) = await PendingOrderAsync(PaymentMethod.Khalti);

        await using var db = NewContext();
        await NewSweeper(db).SweepAsync();

        Assert.Equal(OrderStatus.Pending, await StatusAsync(orderId));
        Assert.Equal(2, await StockAsync(listingId));
    }

    [Fact]
    public async Task A_cash_order_is_not_expired_on_the_online_timetable()
    {
        // The distinction the whole two-window design exists for. A cash order sitting for half
        // an hour is a seller who has not looked at their dashboard, not an abandoned checkout.
        var (orderId, listingId) = await PendingOrderAsync(PaymentMethod.CashOnDelivery);

        await BackdateAsync(orderId, TimeSpan.FromHours(6));

        await using var db = NewContext();
        await NewSweeper(db).SweepAsync();

        Assert.Equal(OrderStatus.Pending, await StatusAsync(orderId));
        Assert.Equal(2, await StockAsync(listingId));
    }

    [Fact]
    public async Task A_cash_order_past_its_much_longer_window_is_expired()
    {
        var (orderId, listingId) = await PendingOrderAsync(PaymentMethod.CashOnDelivery);

        await BackdateAsync(orderId, TimeSpan.FromDays(10));

        await using var db = NewContext();
        await NewSweeper(db).SweepAsync();

        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(orderId));
        Assert.Equal(3, await StockAsync(listingId));
    }

    [Fact]
    public async Task Running_the_sweep_twice_does_not_return_the_stock_twice()
    {
        // The idempotency guarantee. The claim is a conditional update on Status, so only the
        // caller that actually moved the order returns its stock.
        var (orderId, listingId) = await PendingOrderAsync(PaymentMethod.Khalti, listingQuantity: 5, buyQuantity: 2);

        await BackdateAsync(orderId, TimeSpan.FromMinutes(30));

        await using var db = NewContext();
        var sweeper = NewSweeper(db);

        await sweeper.SweepAsync();
        var afterFirst = await StockAsync(listingId);

        await sweeper.SweepAsync();
        await sweeper.SweepAsync();
        var afterThird = await StockAsync(listingId);

        Assert.Equal(5, afterFirst);
        Assert.Equal(afterFirst, afterThird);
    }

    [Fact]
    public async Task Two_sweeps_running_at_once_do_not_return_the_stock_twice()
    {
        var (orderId, listingId) = await PendingOrderAsync(PaymentMethod.Khalti, listingQuantity: 4, buyQuantity: 3);

        await BackdateAsync(orderId, TimeSpan.FromMinutes(30));

        await using var one = NewContext();
        await using var two = NewContext();

        // Two application instances running the same sweep at the same moment.
        await Task.WhenAll(
            NewSweeper(one).SweepAsync(),
            NewSweeper(two).SweepAsync());

        Assert.Equal(4, await StockAsync(listingId));
        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(orderId));
    }

    [Fact]
    public async Task An_expired_order_records_why_and_cancels_its_payment()
    {
        var (orderId, _) = await PendingOrderAsync(PaymentMethod.Khalti);

        await BackdateAsync(orderId, TimeSpan.FromMinutes(30));

        await using var db = NewContext();
        await NewSweeper(db).SweepAsync();

        var order = await db.Orders.AsNoTracking()
            .Where(o => o.PublicId == orderId)
            .Select(o => new { o.CancellationReason, o.ClosedAt, o.CheckoutId })
            .FirstAsync();

        Assert.False(string.IsNullOrWhiteSpace(order.CancellationReason));
        Assert.NotNull(order.ClosedAt);

        var paymentStatus = await db.Payments.AsNoTracking()
            .Where(p => p.CheckoutId == order.CheckoutId)
            .Select(p => p.Status)
            .FirstAsync();

        Assert.Equal(PaymentStatus.Cancelled, paymentStatus);

        // The cancellation is in the order's history, attributed to the system.
        var events = await db.OrderEvents.AsNoTracking()
            .Where(e => e.Order.PublicId == orderId)
            .Select(e => new { e.ToStatus, e.Actor })
            .ToListAsync();

        Assert.Contains(events, e => e.ToStatus == OrderStatus.Cancelled && e.Actor == "System");
    }

    [Fact]
    public async Task An_order_already_cancelled_by_its_buyer_is_not_swept_again()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyerId = Guid.NewGuid();
        var buyer = site.Token(userId: buyerId);
        var listing = await PublishedListingAsync(seller, 3);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer, new CheckoutRequest
        {
            Items = [new CheckoutItemRequest { ListingId = listing.Id, Quantity = 1 }],
            AddressId = addressId,
            PaymentMethod = PaymentMethod.CashOnDelivery,
        }, Guid.NewGuid().ToString());

        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;
        var orderId = result.Orders[0].Id;

        // Made online so the short window applies when the sweep runs below.
        await SetPaymentMethodAsync(orderId, PaymentMethod.Khalti);

        // The buyer cancels; the stock comes back once.
        await SendAsync(HttpMethod.Post, $"api/orders/{orderId}/cancel", buyer,
            new OrderTransitionRequest { Reason = "Changed my mind." });

        Assert.Equal(3, await StockAsync(listing.Id));

        await BackdateAsync(orderId, TimeSpan.FromMinutes(30));

        await using var db = NewContext();
        await NewSweeper(db).SweepAsync();

        // The sweep must not treat an already-cancelled order as pending and restock again.
        Assert.Equal(3, await StockAsync(listing.Id));
    }

    // ---- several orders, several lines ---------------------------------------------

    [Fact]
    public async Task Several_expired_orders_are_swept_in_one_pass()
    {
        var first = await PendingOrderAsync(PaymentMethod.Khalti, listingQuantity: 4, buyQuantity: 2);
        var second = await PendingOrderAsync(PaymentMethod.Khalti, listingQuantity: 5, buyQuantity: 3);
        var third = await PendingOrderAsync(PaymentMethod.Khalti, listingQuantity: 6, buyQuantity: 1);

        foreach (var order in new[] { first, second, third })
        {
            await BackdateAsync(order.OrderId, TimeSpan.FromMinutes(30));
        }

        await using var db = NewContext();
        var result = await NewSweeper(db).SweepAsync();

        Assert.True(result.OrdersExpired >= 3, $"expected at least three orders expired, saw {result.OrdersExpired}");

        foreach (var order in new[] { first, second, third })
        {
            Assert.Equal(OrderStatus.Cancelled, await StatusAsync(order.OrderId));
        }

        // Every listing back to the quantity it was published with.
        Assert.Equal(4, await StockAsync(first.ListingId));
        Assert.Equal(5, await StockAsync(second.ListingId));
        Assert.Equal(6, await StockAsync(third.ListingId));
    }

    [Fact]
    public async Task An_order_with_several_lines_returns_every_line_exactly_once()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());

        // Two listings from one seller, so the checkout produces a single order of two lines.
        var one = await PublishedListingAsync(seller, 5);
        var two = await PublishedListingAsync(seller, 7);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer, new CheckoutRequest
        {
            Items =
            [
                new CheckoutItemRequest { ListingId = one.Id, Quantity = 2 },
                new CheckoutItemRequest { ListingId = two.Id, Quantity = 3 },
            ],
            AddressId = addressId,
            PaymentMethod = PaymentMethod.CashOnDelivery,
        }, Guid.NewGuid().ToString());

        var body = await checkout.Content.ReadAsStringAsync();
        Assert.True(checkout.StatusCode == HttpStatusCode.Created, body);

        var result = JsonSerializer.Deserialize<CheckoutResultDto>(body, Json)!;
        Assert.Single(result.Orders);

        var orderId = result.Orders[0].Id;
        await SetPaymentMethodAsync(orderId, PaymentMethod.Khalti);

        Assert.Equal(3, await StockAsync(one.Id));
        Assert.Equal(4, await StockAsync(two.Id));

        await BackdateAsync(orderId, TimeSpan.FromMinutes(30));

        await using var db = NewContext();
        var sweeper = NewSweeper(db);

        await sweeper.SweepAsync();

        Assert.Equal(5, await StockAsync(one.Id));
        Assert.Equal(7, await StockAsync(two.Id));

        // And a second and third pass leave both lines where they are.
        await sweeper.SweepAsync();
        await sweeper.SweepAsync();

        Assert.Equal(5, await StockAsync(one.Id));
        Assert.Equal(7, await StockAsync(two.Id));
    }

    [Fact]
    public async Task An_order_the_sweep_already_expired_is_not_processed_again()
    {
        var (orderId, listingId) = await PendingOrderAsync(PaymentMethod.Khalti, listingQuantity: 4, buyQuantity: 2);

        await BackdateAsync(orderId, TimeSpan.FromMinutes(30));

        await using var db = NewContext();
        var sweeper = NewSweeper(db);

        var first = await sweeper.SweepAsync();
        Assert.True(first.OrdersExpired >= 1);
        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(orderId));
        Assert.Equal(4, await StockAsync(listingId));

        // The order is Cancelled now, so it is no longer a candidate at all. Backdating it
        // further must not bring it back into the sweep.
        await BackdateAsync(orderId, TimeSpan.FromDays(30));

        await sweeper.SweepAsync();

        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(orderId));
        Assert.Equal(4, await StockAsync(listingId));

        // Expired exactly once, so exactly one cancellation in its history.
        var cancellations = await db.OrderEvents.AsNoTracking()
            .CountAsync(e => e.Order.PublicId == orderId && e.ToStatus == OrderStatus.Cancelled);

        Assert.Equal(1, cancellations);
    }

    [Fact]
    public async Task Expiring_while_the_buyer_cancels_returns_the_stock_exactly_once()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, 5);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer, new CheckoutRequest
        {
            Items = [new CheckoutItemRequest { ListingId = listing.Id, Quantity = 2 }],
            AddressId = addressId,
            PaymentMethod = PaymentMethod.CashOnDelivery,
        }, Guid.NewGuid().ToString());

        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;
        var orderId = result.Orders[0].Id;

        await SetPaymentMethodAsync(orderId, PaymentMethod.Khalti);
        await BackdateAsync(orderId, TimeSpan.FromMinutes(30));

        Assert.Equal(3, await StockAsync(listing.Id));

        // The sweep and the buyer race for the same order. Both claim it with a conditional
        // update on Status, so exactly one of them can win.
        await using var db = NewContext();

        var sweep = NewSweeper(db).SweepAsync();
        var cancel = SendAsync(HttpMethod.Post, $"api/orders/{orderId}/cancel", buyer,
            new OrderTransitionRequest { Reason = "Changed my mind." });

        await Task.WhenAll(sweep, cancel);

        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(orderId));

        // Whoever won, the two copies came back once and only once.
        Assert.Equal(5, await StockAsync(listing.Id));
    }

    // ---- the payment is shared by the whole checkout --------------------------------

    [Fact]
    public async Task A_checkout_keeps_its_payment_while_a_sibling_order_is_still_active()
    {
        var checkout = await TwoSellerCheckoutAsync();

        // One seller accepts their order; the other never responds.
        var confirm = await SendAsync(
            HttpMethod.Post, $"api/seller/orders/{checkout.OrderA}/confirm", checkout.SellerAToken);
        Assert.True(confirm.IsSuccessStatusCode, await confirm.Content.ReadAsStringAsync());
        Assert.Equal(OrderStatus.Confirmed, await StatusAsync(checkout.OrderA));

        await BackdateAsync(checkout.OrderB, TimeSpan.FromDays(30));

        await using var db = NewContext();
        await NewSweeper(db).SweepAsync();

        // The abandoned order ends and gives its stock back.
        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(checkout.OrderB));
        Assert.Equal(3, await StockAsync(checkout.ListingB));

        // The confirmed order is untouched, and so is the stock it holds.
        Assert.Equal(OrderStatus.Confirmed, await StatusAsync(checkout.OrderA));
        Assert.Equal(2, await StockAsync(checkout.ListingA));

        // The payment covers both orders. Cancelling it here would leave the confirmed order
        // permanently unpayable, because Cancelled is terminal for a payment.
        Assert.Equal(PaymentStatus.Pending, await PaymentStatusAsync(checkout.CheckoutId));
    }

    [Fact]
    public async Task A_checkout_loses_its_payment_once_every_order_has_ended()
    {
        var checkout = await TwoSellerCheckoutAsync();

        await BackdateAsync(checkout.OrderA, TimeSpan.FromDays(30));
        await BackdateAsync(checkout.OrderB, TimeSpan.FromDays(30));

        await using var db = NewContext();
        await NewSweeper(db).SweepAsync();

        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(checkout.OrderA));
        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(checkout.OrderB));

        Assert.Equal(3, await StockAsync(checkout.ListingA));
        Assert.Equal(3, await StockAsync(checkout.ListingB));

        // Nothing from this checkout is alive any more, so the payment goes with it.
        Assert.Equal(PaymentStatus.Cancelled, await PaymentStatusAsync(checkout.CheckoutId));
    }

    // ---- what the sweep must not do -------------------------------------------------

    [Fact]
    public void The_sweep_has_no_way_to_reach_a_payment_provider()
    {
        // Structural rather than behavioural, and the stronger statement for it: expiry cannot
        // charge, verify or refund anything because it is handed nothing that could. Moving
        // money belongs to the payment phase, and a provider call inside a sweep would also mean
        // a network round trip while holding row locks.
        var dependencies = typeof(OrderExpiryService)
            .GetConstructors()
            .Single()
            .GetParameters()
            .Select(p => p.ParameterType)
            .ToArray();

        Assert.DoesNotContain(dependencies, t => t == typeof(IPaymentProvider));
        Assert.DoesNotContain(dependencies, t => t == typeof(IPaymentProviderRegistry));
        Assert.All(dependencies, t =>
            Assert.DoesNotContain("Payment", t.Name, StringComparison.OrdinalIgnoreCase));
    }

    // ---- helpers for the two-seller cases -------------------------------------------

    private sealed record TwoSellerCheckout(
        Guid CheckoutId,
        Guid OrderA,
        Guid OrderB,
        Guid ListingA,
        Guid ListingB,
        string SellerAToken);

    /// <summary>
    /// One checkout across two sellers, which produces two orders sharing one payment.
    /// </summary>
    /// <remarks>
    /// Left as cash on delivery so neither order is picked up by the short online window; each
    /// test backdates whichever order it wants the sweep to find.
    /// </remarks>
    private async Task<TwoSellerCheckout> TwoSellerCheckoutAsync()
    {
        var sellerAId = Guid.NewGuid();
        var sellerA = site.Token(userId: sellerAId);
        var sellerB = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());

        var listingA = await PublishedListingAsync(sellerA, 3);
        var listingB = await PublishedListingAsync(sellerB, 3);
        var addressId = await AddressForAsync(buyer);

        var response = await SendAsync(HttpMethod.Post, "api/checkout", buyer, new CheckoutRequest
        {
            Items =
            [
                new CheckoutItemRequest { ListingId = listingA.Id, Quantity = 1 },
                new CheckoutItemRequest { ListingId = listingB.Id, Quantity = 1 },
            ],
            AddressId = addressId,
            PaymentMethod = PaymentMethod.CashOnDelivery,
        }, Guid.NewGuid().ToString());

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, body);

        var result = JsonSerializer.Deserialize<CheckoutResultDto>(body, Json)!;

        Assert.Equal(2, result.Orders.Count);

        var orderA = result.Orders.Single(o => o.SellerId == sellerAId);
        var orderB = result.Orders.Single(o => o.SellerId != sellerAId);

        return new TwoSellerCheckout(
            result.CheckoutId, orderA.Id, orderB.Id, listingA.Id, listingB.Id, sellerA);
    }

    private async Task<PaymentStatus> PaymentStatusAsync(Guid checkoutId)
    {
        await using var db = NewContext();

        return await db.Payments.AsNoTracking()
            .Where(p => p.CheckoutId == checkoutId)
            .Select(p => p.Status)
            .FirstAsync();
    }

    [Fact]
    public async Task The_windows_are_configurable()
    {
        var (orderId, listingId) = await PendingOrderAsync(PaymentMethod.Khalti);

        await BackdateAsync(orderId, TimeSpan.FromMinutes(2));

        await using var db = NewContext();

        // Default window is 15 minutes, so a two-minute-old order survives it.
        await NewSweeper(db).SweepAsync();
        Assert.Equal(OrderStatus.Pending, await StatusAsync(orderId));

        // With a one-minute window it does not.
        await NewSweeper(db, new CheckoutOptions { OnlineUnpaidExpiryMinutes = 1 }).SweepAsync();
        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(orderId));
        Assert.Equal(3, await StockAsync(listingId));
    }
}
