namespace Acme.Shop.Orders;

/// <summary>An order, on the wire.</summary>
/// <param name="Id">The order's identity.</param>
/// <param name="Customer">Who placed it.</param>
/// <param name="Status">Its status, as a name: <c>placed</c>, <c>paid</c>, <c>shipped</c> or <c>cancelled</c>.</param>
/// <param name="Total">The sum of its lines.</param>
public sealed record OrderResponse(Guid Id, string Customer, string Status, decimal Total);
