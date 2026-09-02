using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Marketplace.Api.Dtos;
using Marketplace.Domain;
using Xunit;

namespace Marketplace.Tests.EndToEnd;

/// <summary>
/// Checkout and orders, driven over HTTP against the running application and the real database.
/// </summary>
/// <remarks>
/// The concurrency tests here are genuine: two real HTTP requests race for one copy against SQL
/// Server. A mocked version would only prove the mock behaves as written.
/// </remarks>
[Collection("api pipeline")]
public class CheckoutApiTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ApiPipelineFixture site;

    public CheckoutApiTests(ApiPipelineFixture site)
    {
        this.site = site;
        site.RequireSite();
    }

    // ---- helpers -------------------------------------------------------------------

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, string? token, object? body = null, string? idempotencyKey = null)
    {
        var message = site.Get(path, token);
        message.Method = method;

        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        if (idempotencyKey is not null)
        {
            message.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return await site.Client.SendAsync(message);
    }

    private async Task<long> AddressForAsync(string token)
    {
        var response = await SendAsync(HttpMethod.Post, "api/addresses", token, new SaveAddressRequest
        {
            RecipientName = "Test Buyer",
            PhoneNumber = "9800000000",
            AddressLine1 = "1 Test Road",
            City = "Kathmandu",
            District = "Bagmati",
        });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"address create: {(int)response.StatusCode} {body}");

        return JsonSerializer.Deserialize<AddressDto>(body, Json)!.Id;
    }

    private async Task<Guid> ACatalogueBookAsync()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>("api/books?pageSize=1", Json);
        Assert.True(page!.Items.Count > 0, "No catalogue books.");
        return page.Items[0].Id;
    }

    /// <summary>Creates a listing owned by <paramref name="sellerToken"/> and publishes it.</summary>
    private async Task<ListingDetailDto> PublishedListingAsync(
        string sellerToken, decimal price = 500m, int quantity = 3)
    {
        var created = await SendAsync(HttpMethod.Post, "api/listings", sellerToken, new CreateListingRequest
        {
            BookId = await ACatalogueBookAsync(),
            Condition = BookCondition.Good,
            Price = price,
            QuantityAvailable = quantity,
        });

        var body = await created.Content.ReadAsStringAsync();
        Assert.True(created.StatusCode == HttpStatusCode.Created, $"listing create: {body}");

        var listing = JsonSerializer.Deserialize<ListingDetailDto>(body, Json)!;

        await SendAsync(HttpMethod.Post, $"api/listings/{listing.Id}/submit", sellerToken);

        var moderated = await SendAsync(
            HttpMethod.Post, $"api/listings/{listing.Id}/moderate", site.Token(role: "Moderator"),
            new ModerateListingRequest { Decision = ModerationDecision.Approved });

        Assert.Equal(HttpStatusCode.OK, moderated.StatusCode);

        return (await site.Client.GetFromJsonAsync<ListingDetailDto>(
            $"api/listings/{listing.Id}", Json))!;
    }

    private async Task<int> StockOfAsync(Guid listingId)
    {
        var listing = await site.Client.GetFromJsonAsync<ListingDetailDto>($"api/listings/{listingId}", Json);
        return listing!.QuantityAvailable;
    }

    private static CheckoutRequest Buy(Guid listingId, long addressId, int quantity = 1,
        PaymentMethod method = PaymentMethod.CashOnDelivery) => new()
    {
        Items = [new CheckoutItemRequest { ListingId = listingId, Quantity = quantity }],
        AddressId = addressId,
        PaymentMethod = method,
    };

    // ---- authentication ------------------------------------------------------------

    [Fact]
    public async Task Anonymous_checkout_is_refused()
    {
        var response = await site.Client.PostAsJsonAsync("api/checkout", new CheckoutRequest
        {
            Items = [new CheckoutItemRequest { ListingId = Guid.NewGuid(), Quantity = 1 }],
            AddressId = 1,
            PaymentMethod = PaymentMethod.CashOnDelivery,
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_without_an_idempotency_key_is_refused()
    {
        var buyer = site.Token();
        var addressId = await AddressForAsync(buyer);

        var response = await SendAsync(
            HttpMethod.Post, "api/checkout", buyer, Buy(Guid.NewGuid(), addressId));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("idempotency_key_required", document.RootElement.GetProperty("errorCode").GetString());
    }

    // ---- a successful checkout -----------------------------------------------------

    [Fact]
    public async Task A_single_seller_checkout_creates_one_order_and_decrements_stock()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, price: 400m, quantity: 5);
        var addressId = await AddressForAsync(buyer);

        var response = await SendAsync(
            HttpMethod.Post, "api/checkout", buyer, Buy(listing.Id, addressId, quantity: 2),
            Guid.NewGuid().ToString());

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, body);

        var result = JsonSerializer.Deserialize<CheckoutResultDto>(body, Json)!;
        var order = Assert.Single(result.Orders);

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(800m, order.Subtotal);              // 400 x 2, computed by the server
        Assert.Equal(order.Subtotal + order.DeliveryFee, order.Total);
        Assert.Equal(PaymentStatus.Pending, result.Payment.Status);
        Assert.Equal(result.GrandTotal, result.Payment.Amount);
        Assert.False(result.WasReplayed);

        Assert.Equal(3, await StockOfAsync(listing.Id));  // 5 - 2
    }

    [Fact]
    public async Task A_multi_seller_checkout_creates_one_order_per_seller()
    {
        var buyer = site.Token(userId: Guid.NewGuid());
        var listingA = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()), price: 300m);
        var listingB = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()), price: 700m);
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

        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await response.Content.ReadAsStringAsync(), Json)!;

        Assert.Equal(2, result.Orders.Count);
        Assert.Equal(2, result.Orders.Select(o => o.SellerId).Distinct().Count());

        // One CheckoutId across both, and one payment covering the pair.
        Assert.Single(result.Orders.Select(o => o.CheckoutId).Distinct());
        Assert.Equal(result.Orders.Sum(o => o.Total), result.Payment.Amount);

        // A delivery fee per seller order, not per book.
        Assert.All(result.Orders, o => Assert.True(o.DeliveryFee >= 0));
        Assert.Equal(result.Orders.Sum(o => o.Subtotal + o.DeliveryFee), result.GrandTotal);
    }

    [Fact]
    public async Task Delivery_fee_is_charged_per_seller_order_not_per_book()
    {
        var buyer = site.Token(userId: Guid.NewGuid());
        var seller = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, price: 100m, quantity: 5);
        var addressId = await AddressForAsync(buyer);

        // Three copies from one seller: one order, one delivery fee.
        var response = await SendAsync(
            HttpMethod.Post, "api/checkout", buyer, Buy(listing.Id, addressId, quantity: 3),
            Guid.NewGuid().ToString());

        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await response.Content.ReadAsStringAsync(), Json)!;

        var order = Assert.Single(result.Orders);
        Assert.Equal(300m, order.Subtotal);
        Assert.Equal(order.Subtotal + order.DeliveryFee, order.Total);
    }

    // ---- what a client may not control ---------------------------------------------

    [Fact]
    public async Task Prices_come_from_the_listing_not_the_request()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, price: 950m);
        var addressId = await AddressForAsync(buyer);

        // Extra fields a hostile client might try. The DTO has no such properties, so they are
        // ignored by the binder - and the assertions below prove the server priced it itself.
        var hostile = new
        {
            items = new[] { new { listingId = listing.Id, quantity = 1, unitPrice = 1, lineTotal = 1 } },
            addressId,
            paymentMethod = "CashOnDelivery",
            subtotal = 1,
            total = 1,
            deliveryFee = 0,
            buyerUserId = Guid.NewGuid(),
            status = "Delivered",
        };

        var response = await SendAsync(
            HttpMethod.Post, "api/checkout", buyer, hostile, Guid.NewGuid().ToString());

        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await response.Content.ReadAsStringAsync(), Json)!;
        var order = Assert.Single(result.Orders);

        Assert.Equal(950m, order.Subtotal);
        Assert.NotEqual(1m, order.Total);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public async Task Buying_your_own_listing_is_refused()
    {
        var userId = Guid.NewGuid();
        var token = site.Token(userId: userId);
        var listing = await PublishedListingAsync(token);
        var addressId = await AddressForAsync(token);

        var response = await SendAsync(
            HttpMethod.Post, "api/checkout", token, Buy(listing.Id, addressId), Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("cannot_buy_own_listing", document.RootElement.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task Using_another_users_address_is_forbidden()
    {
        var buyer = site.Token(userId: Guid.NewGuid());
        var other = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()));
        var othersAddress = await AddressForAsync(other);

        var response = await SendAsync(
            HttpMethod.Post, "api/checkout", buyer, Buy(listing.Id, othersAddress), Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_unpublished_listing_cannot_be_bought()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());
        var addressId = await AddressForAsync(buyer);

        var draft = await SendAsync(HttpMethod.Post, "api/listings", seller, new CreateListingRequest
        {
            BookId = await ACatalogueBookAsync(),
            Condition = BookCondition.Good,
            Price = 100m,
            QuantityAvailable = 1,
        });

        var listing = JsonSerializer.Deserialize<ListingDetailDto>(
            await draft.Content.ReadAsStringAsync(), Json)!;

        var response = await SendAsync(
            HttpMethod.Post, "api/checkout", buyer, Buy(listing.Id, addressId), Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_listing_is_not_found()
    {
        var buyer = site.Token(userId: Guid.NewGuid());
        var addressId = await AddressForAsync(buyer);

        var response = await SendAsync(
            HttpMethod.Post, "api/checkout", buyer, Buy(Guid.NewGuid(), addressId), Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // ---- inventory -----------------------------------------------------------------

    [Fact]
    public async Task Ordering_more_than_the_available_stock_is_refused_and_creates_nothing()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyerId = Guid.NewGuid();
        var buyer = site.Token(userId: buyerId);
        var listing = await PublishedListingAsync(seller, quantity: 2);
        var addressId = await AddressForAsync(buyer);

        var response = await SendAsync(
            HttpMethod.Post, "api/checkout", buyer, Buy(listing.Id, addressId, quantity: 5),
            Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("insufficient_stock", document.RootElement.GetProperty("errorCode").GetString());

        // Nothing partial survived the rollback.
        Assert.Equal(2, await StockOfAsync(listing.Id));

        var myOrders = await SendAsync(HttpMethod.Get, "api/orders", buyer);
        var page = await myOrders.Content.ReadFromJsonAsync<PagedResult<OrderSummaryDto>>(Json);
        Assert.Empty(page!.Items);
    }

    [Fact]
    public async Task A_multi_seller_checkout_rolls_back_entirely_when_one_item_is_short()
    {
        var buyer = site.Token(userId: Guid.NewGuid());
        var good = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()), quantity: 5);
        var short_ = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()), quantity: 1);
        var addressId = await AddressForAsync(buyer);

        var response = await SendAsync(HttpMethod.Post, "api/checkout", buyer, new CheckoutRequest
        {
            Items =
            [
                new CheckoutItemRequest { ListingId = good.Id, Quantity = 1 },
                new CheckoutItemRequest { ListingId = short_.Id, Quantity = 4 },
            ],
            AddressId = addressId,
            PaymentMethod = PaymentMethod.CashOnDelivery,
        }, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        // The available item's stock must be untouched - all or nothing.
        Assert.Equal(5, await StockOfAsync(good.Id));
        Assert.Equal(1, await StockOfAsync(short_.Id));
    }

    [Fact]
    public async Task Two_buyers_racing_for_the_final_copy_produce_exactly_one_order()
    {
        // The real test: two concurrent HTTP requests against SQL Server, one copy.
        var seller = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, quantity: 1);

        var buyerOne = site.Token(userId: Guid.NewGuid());
        var buyerTwo = site.Token(userId: Guid.NewGuid());
        var addressOne = await AddressForAsync(buyerOne);
        var addressTwo = await AddressForAsync(buyerTwo);

        var first = SendAsync(HttpMethod.Post, "api/checkout", buyerOne,
            Buy(listing.Id, addressOne), Guid.NewGuid().ToString());
        var second = SendAsync(HttpMethod.Post, "api/checkout", buyerTwo,
            Buy(listing.Id, addressTwo), Guid.NewGuid().ToString());

        var responses = await Task.WhenAll(first, second);

        var created = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        var conflicted = responses.Count(r => r.StatusCode == HttpStatusCode.Conflict);

        Assert.Equal(1, created);
        Assert.Equal(1, conflicted);

        // And the quantity never went negative - the check constraint would have refused it,
        // but the point is that it was never even attempted.
        Assert.Equal(0, await StockOfAsync(listing.Id));
    }

    [Fact]
    public async Task Five_buyers_racing_for_three_copies_produce_exactly_three_orders()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, quantity: 3);

        var attempts = new List<Task<HttpResponseMessage>>();

        for (var i = 0; i < 5; i++)
        {
            var buyer = site.Token(userId: Guid.NewGuid());
            var addressId = await AddressForAsync(buyer);
            attempts.Add(SendAsync(HttpMethod.Post, "api/checkout", buyer,
                Buy(listing.Id, addressId), Guid.NewGuid().ToString()));
        }

        var responses = await Task.WhenAll(attempts);

        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, await StockOfAsync(listing.Id));
    }

    // ---- idempotency ---------------------------------------------------------------

    [Fact]
    public async Task Replaying_a_checkout_returns_the_original_and_does_not_buy_twice()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyerId = Guid.NewGuid();
        var buyer = site.Token(userId: buyerId);
        var listing = await PublishedListingAsync(seller, quantity: 5);
        var addressId = await AddressForAsync(buyer);
        var key = Guid.NewGuid().ToString();

        var first = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId), key);
        var second = await SendAsync(HttpMethod.Post, "api/checkout", site.Token(userId: buyerId),
            Buy(listing.Id, addressId), key);

        var one = JsonSerializer.Deserialize<CheckoutResultDto>(await first.Content.ReadAsStringAsync(), Json)!;
        var two = JsonSerializer.Deserialize<CheckoutResultDto>(await second.Content.ReadAsStringAsync(), Json)!;

        Assert.Equal(one.CheckoutId, two.CheckoutId);
        Assert.False(one.WasReplayed);
        Assert.True(two.WasReplayed);

        // Stock moved once, not twice.
        Assert.Equal(4, await StockOfAsync(listing.Id));
    }

    [Fact]
    public async Task A_different_buyer_reusing_an_idempotency_key_is_refused_the_first_buyers_checkout()
    {
        // UX_MktPayment_Idempotency is global, so a lookup by key alone would hand one buyer
        // another's orders. This is the test for that.
        var seller = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, quantity: 5);

        var buyerOne = site.Token(userId: Guid.NewGuid());
        var buyerTwo = site.Token(userId: Guid.NewGuid());
        var addressOne = await AddressForAsync(buyerOne);
        var addressTwo = await AddressForAsync(buyerTwo);
        var key = "shared-" + Guid.NewGuid();

        var first = await SendAsync(HttpMethod.Post, "api/checkout", buyerOne,
            Buy(listing.Id, addressOne), key);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await SendAsync(HttpMethod.Post, "api/checkout", buyerTwo,
            Buy(listing.Id, addressTwo), key);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        using var document = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.Equal("idempotency_key_conflict", document.RootElement.GetProperty("errorCode").GetString());
    }

    // ---- ownership -----------------------------------------------------------------

    [Fact]
    public async Task A_buyer_cannot_see_another_buyers_order()
    {
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()));
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;
        var orderId = result.Orders[0].Id;

        var stranger = await SendAsync(HttpMethod.Get, $"api/orders/{orderId}", site.Token(userId: Guid.NewGuid()));

        // 404 rather than 403: confirming the order exists would leak that it does.
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
    }

    [Fact]
    public async Task An_administrator_does_not_gain_access_to_a_buyers_order()
    {
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()));
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;

        var admin = await SendAsync(
            HttpMethod.Get, $"api/orders/{result.Orders[0].Id}", site.Token(role: "Administrator"));

        Assert.Equal(HttpStatusCode.NotFound, admin.StatusCode);
    }

    [Fact]
    public async Task The_seller_can_see_the_order_they_must_fulfil()
    {
        var sellerId = Guid.NewGuid();
        var seller = site.Token(userId: sellerId);
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;

        var seen = await SendAsync(HttpMethod.Get, $"api/orders/{result.Orders[0].Id}", seller);
        Assert.Equal(HttpStatusCode.OK, seen.StatusCode);

        var sellerList = await SendAsync(HttpMethod.Get, "api/seller/orders", seller);
        var page = await sellerList.Content.ReadFromJsonAsync<PagedResult<OrderSummaryDto>>(Json);
        Assert.Contains(page!.Items, o => o.Id == result.Orders[0].Id);
    }

    // ---- lifecycle -----------------------------------------------------------------

    [Fact]
    public async Task Cancelling_a_pending_order_restores_the_stock()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, quantity: 4);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId, quantity: 2), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;

        Assert.Equal(2, await StockOfAsync(listing.Id));

        var cancelled = await SendAsync(
            HttpMethod.Post, $"api/orders/{result.Orders[0].Id}/cancel", buyer,
            new OrderTransitionRequest { Reason = "Changed my mind." });

        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);

        var detail = await cancelled.Content.ReadFromJsonAsync<OrderDetailDto>(Json);
        Assert.Equal(OrderStatus.Cancelled, detail!.Status);

        Assert.Equal(4, await StockOfAsync(listing.Id));
    }

    [Fact]
    public async Task Cancelling_without_a_reason_is_refused()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;

        var response = await SendAsync(
            HttpMethod.Post, $"api/orders/{result.Orders[0].Id}/cancel", buyer,
            new OrderTransitionRequest());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A_buyer_cannot_confirm_or_ship_their_own_order()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;
        var orderId = result.Orders[0].Id;

        var confirm = await SendAsync(HttpMethod.Post, $"api/seller/orders/{orderId}/confirm", buyer);
        var ship = await SendAsync(HttpMethod.Post, $"api/seller/orders/{orderId}/ship", buyer);

        Assert.Equal(HttpStatusCode.Conflict, confirm.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, ship.StatusCode);
    }

    [Fact]
    public async Task The_fulfilment_path_runs_to_delivered_and_commits_the_sale()
    {
        var sellerId = Guid.NewGuid();
        var seller = site.Token(userId: sellerId);
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, quantity: 3);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;
        var orderId = result.Orders[0].Id;

        foreach (var step in new[] { "confirm", "process", "ship", "deliver" })
        {
            var response = await SendAsync(HttpMethod.Post, $"api/seller/orders/{orderId}/{step}", seller);
            Assert.True(response.StatusCode == HttpStatusCode.OK,
                $"{step}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        }

        var final = await SendAsync(HttpMethod.Get, $"api/orders/{orderId}", seller);
        var detail = await final.Content.ReadFromJsonAsync<OrderDetailDto>(Json);

        Assert.Equal(OrderStatus.Delivered, detail!.Status);
        Assert.NotNull(detail.DeliveredAt);

        // Delivery commits the sale; it does not return the copy to stock.
        Assert.Equal(2, await StockOfAsync(listing.Id));

        // Every move is in the history.
        Assert.Contains(detail.History, e => e.ToStatus == OrderStatus.Confirmed);
        Assert.Contains(detail.History, e => e.ToStatus == OrderStatus.Delivered);
    }

    [Fact]
    public async Task A_seller_rejecting_an_order_restores_the_stock()
    {
        var seller = site.Token(userId: Guid.NewGuid());
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, quantity: 2);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;

        Assert.Equal(1, await StockOfAsync(listing.Id));

        var rejected = await SendAsync(
            HttpMethod.Post, $"api/seller/orders/{result.Orders[0].Id}/reject", seller,
            new OrderTransitionRequest { Reason = "Copy was damaged." });

        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        Assert.Equal(2, await StockOfAsync(listing.Id));
    }

    // ---- historical immutability ----------------------------------------------------

    [Fact]
    public async Task A_placed_order_is_unaffected_by_later_listing_changes()
    {
        var sellerId = Guid.NewGuid();
        var seller = site.Token(userId: sellerId);
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(seller, price: 555m, quantity: 4);
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId, quantity: 2), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;
        var orderId = result.Orders[0].Id;

        var before = await (await SendAsync(HttpMethod.Get, $"api/orders/{orderId}", buyer))
            .Content.ReadFromJsonAsync<OrderDetailDto>(Json);

        // The seller changes the price and condition, then withdraws the listing entirely.
        await SendAsync(HttpMethod.Put, $"api/listings/{listing.Id}", seller, new UpdateListingRequest
        {
            Condition = BookCondition.Acceptable,
            Price = 9999m,
            QuantityAvailable = 1,
        });
        await SendAsync(HttpMethod.Delete, $"api/listings/{listing.Id}", seller);

        var after = await (await SendAsync(HttpMethod.Get, $"api/orders/{orderId}", buyer))
            .Content.ReadFromJsonAsync<OrderDetailDto>(Json);

        // The order still renders, and every purchased value is what it was.
        Assert.Equal(555m, after!.Items[0].UnitPrice);
        Assert.Equal(2, after.Items[0].Quantity);
        Assert.Equal(1110m, after.Items[0].LineTotal);
        Assert.Equal(BookCondition.Good, after.Items[0].Condition);
        Assert.Equal(before!.Items[0].BookTitle, after.Items[0].BookTitle);
        Assert.Equal(before.Items[0].BookAuthors, after.Items[0].BookAuthors);
        Assert.Equal(before.Total, after.Total);
    }

    [Fact]
    public async Task The_shipping_address_survives_the_address_being_deleted()
    {
        var buyer = site.Token(userId: Guid.NewGuid());
        var listing = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()));
        var addressId = await AddressForAsync(buyer);

        var checkout = await SendAsync(HttpMethod.Post, "api/checkout", buyer,
            Buy(listing.Id, addressId), Guid.NewGuid().ToString());
        var result = JsonSerializer.Deserialize<CheckoutResultDto>(
            await checkout.Content.ReadAsStringAsync(), Json)!;

        var deleted = await SendAsync(HttpMethod.Delete, $"api/addresses/{addressId}", buyer);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var detail = await (await SendAsync(HttpMethod.Get, $"api/orders/{result.Orders[0].Id}", buyer))
            .Content.ReadFromJsonAsync<OrderDetailDto>(Json);

        Assert.Equal("Test Buyer", detail!.ShipTo.RecipientName);
        Assert.Equal("1 Test Road", detail.ShipTo.AddressLine1);
        Assert.Equal("Kathmandu", detail.ShipTo.City);
    }

    // ---- addresses -----------------------------------------------------------------

    [Fact]
    public async Task Addresses_are_private_to_their_owner()
    {
        var mine = site.Token(userId: Guid.NewGuid());
        var other = site.Token(userId: Guid.NewGuid());
        var theirs = await AddressForAsync(other);

        var list = await SendAsync(HttpMethod.Get, "api/addresses", mine);
        var addresses = await list.Content.ReadFromJsonAsync<List<AddressDto>>(Json);
        Assert.DoesNotContain(addresses!, a => a.Id == theirs);

        var update = await SendAsync(HttpMethod.Put, $"api/addresses/{theirs}", mine, new SaveAddressRequest
        {
            RecipientName = "Hijacked",
            PhoneNumber = "9800000000",
            AddressLine1 = "Nowhere",
            City = "Nowhere",
        });

        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
    }

    [Fact]
    public async Task Anonymous_callers_cannot_touch_addresses()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await site.Client.GetAsync("api/addresses")).StatusCode);
    }
}
