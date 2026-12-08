namespace Acme.Shop.Orders;

/// <summary>One line of an order, on the wire.</summary>
/// <param name="Sku">The product's stock-keeping unit.</param>
/// <param name="Quantity">How many.</param>
/// <param name="UnitPrice">The price of one.</param>
public sealed record OrderLineDto(string Sku, int Quantity, decimal UnitPrice);
