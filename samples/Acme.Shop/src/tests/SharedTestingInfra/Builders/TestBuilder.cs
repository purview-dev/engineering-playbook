using Acme.Shop.Domain.Orders;
using Purview.Results;

namespace Acme.Shop.Builders;

/// <summary>The single means by which a test creates domain content.</summary>
/// <remarks>
/// An omitted argument is generated; a supplied one is used exactly. Factories are flat because a
/// public nested type is a build error under the SDK (<c>CA1034</c>).
/// </remarks>
public static class TestBuilder
{
	/// <summary>The generator every factory draws from.</summary>
	internal static Faker Faker { get; } = new();

	/// <summary>Creates an order line.</summary>
	/// <param name="sku">The product; omitted generates one.</param>
	/// <param name="quantity">How many; omitted generates one.</param>
	/// <param name="unitPrice">The price of one; omitted generates one.</param>
	/// <returns>The line.</returns>
	public static OrderLine OrderLine(string? sku = null, int? quantity = null, decimal? unitPrice = null) =>
		new(
			sku ?? Faker.Commerce.Ean8(),
			quantity ?? Faker.Random.Int(1, 10),
			unitPrice ?? Math.Round(Faker.Random.Decimal(0.5m, 50m), 2)
		);

	/// <summary>Creates a placed order.</summary>
	/// <param name="customer">Who placed it; omitted generates one.</param>
	/// <param name="lines">What is in it; omitted generates two lines.</param>
	/// <returns>The order.</returns>
	/// <remarks>
	/// <c>Throw()</c> is the result type's escape hatch: a builder only asks for valid values, so a
	/// rejection here is a bug in the test and stops it at this line.
	/// </remarks>
	public static Order Order(string? customer = null, IReadOnlyList<OrderLine>? lines = null) =>
		Domain.Orders.Order.Place(customer ?? Faker.Company.CompanyName(), lines ?? [OrderLine(), OrderLine()]).Throw();
}
