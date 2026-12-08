namespace Acme.Shop.Domain.Orders;

/// <summary>An order's identity.</summary>
/// <param name="Value">The identifier.</param>
public sealed record OrderId(Guid Value)
{
	/// <summary>Creates a new, ordered identifier.</summary>
	/// <returns>The identifier.</returns>
	public static OrderId New() => new(Guid.CreateVersion7());

	/// <inheritdoc />
	public override string ToString() => Value.ToString();
}
