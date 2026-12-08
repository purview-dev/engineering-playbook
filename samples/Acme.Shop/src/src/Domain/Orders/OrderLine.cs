namespace Acme.Shop.Domain.Orders;

/// <summary>One line of an order: a quantity of one product at one price.</summary>
/// <param name="Sku">The product's stock-keeping unit.</param>
/// <param name="Quantity">How many.</param>
/// <param name="UnitPrice">The price of one.</param>
public readonly record struct OrderLine(string Sku, int Quantity, decimal UnitPrice)
{
	/// <summary>The line's total.</summary>
	public decimal Total => Quantity * UnitPrice;
}
