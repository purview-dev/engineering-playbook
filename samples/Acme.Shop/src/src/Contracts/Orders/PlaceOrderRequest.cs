namespace Acme.Shop.Orders;

/// <summary>The body of a request to place an order.</summary>
/// <param name="Customer">Who is placing it.</param>
/// <param name="Lines">What is in it.</param>
public sealed record PlaceOrderRequest(string? Customer, IReadOnlyList<OrderLineDto> Lines);
