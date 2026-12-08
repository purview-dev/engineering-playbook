using Acme.Shop.Builders;

namespace Acme.Shop.Domain.Orders;

/// <summary>Tests for <see cref="Order"/>.</summary>
public sealed class OrderTests
{
	[Test]
	public async Task Place_GivenACustomerAndLines_ReturnsAPlacedOrder()
	{
		// Arrange
		OrderLine[] lines =
		[
			TestBuilder.OrderLine(quantity: 2, unitPrice: 3m),
			TestBuilder.OrderLine(quantity: 1, unitPrice: 4m),
		];

		// Act
		var result = Order.Place("  Acme Ltd  ", lines);

		// Assert
		await Assert.That(result.IsSuccess).IsTrue();
		await Assert.That(result.Value.Customer).IsEqualTo("Acme Ltd");
		await Assert.That(result.Value.Total).IsEqualTo(10m);
		await Assert.That(result.Value.Status is Placed).IsTrue();
	}

	[Test]
	[Arguments("")]
	[Arguments(" ")]
	[Arguments(null)]
	public async Task Place_GivenNoCustomer_ReturnsCustomerMissing(string? customer)
	{
		// Arrange
		OrderLine[] lines = [TestBuilder.OrderLine()];

		// Act
		var result = Order.Place(customer, lines);

		// Assert
		await Assert.That(result.Error is OrderCustomerMissing).IsTrue();
	}

	[Test]
	public async Task Place_GivenNoLines_ReturnsHasNoLines()
	{
		// Arrange
		// Act
		var result = Order.Place("Acme Ltd", []);

		// Assert
		await Assert.That(result.Error is OrderHasNoLines).IsTrue();
	}

	[Test]
	public async Task Cancel_GivenAPlacedOrder_ReturnsItCancelledWithTheReason()
	{
		// Arrange
		var order = TestBuilder.Order();

		// Act
		var result = order.Cancel("customer changed their mind");

		// Assert
		await Assert.That(result.Value.Status is Cancelled { Reason: "customer changed their mind" }).IsTrue();
	}

	[Test]
	public async Task Cancel_GivenACancelledOrder_ReturnsNotCancellable()
	{
		// Arrange
		var cancelled = TestBuilder.Order().Cancel("first").Value;

		// Act
		var result = cancelled.Cancel("second");

		// Assert
		await Assert.That(result.Error is OrderNotCancellable { Status: Cancelled }).IsTrue();
	}
}
