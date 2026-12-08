using Acme.Shop.Builders;
using Acme.Shop.Domain.Orders;

namespace Acme.Shop.Application.Orders;

/// <summary>Tests for <see cref="OrderService"/>, against a TUnit.Mocks substitute for its port.</summary>
public sealed class OrderServiceTests
{
	[Test]
	public async Task PlaceAsync_GivenAValidOrder_StoresIt(CancellationToken cancellationToken)
	{
		// Arrange
		var repository = Mock.Of<IOrderRepository>();
		OrderService service = new(repository.Object);

		// Act
		var result = await service.PlaceAsync("Acme Ltd", [TestBuilder.OrderLine()], cancellationToken);

		// Assert
		await Assert.That(result.IsSuccess).IsTrue();
		repository.SaveAsync(Any(), Any()).WasCalled(Times.Once);
	}

	[Test]
	public async Task PlaceAsync_GivenNoLines_StoresNothing(CancellationToken cancellationToken)
	{
		// Arrange
		var repository = Mock.Of<IOrderRepository>();
		OrderService service = new(repository.Object);

		// Act
		var result = await service.PlaceAsync("Acme Ltd", [], cancellationToken);

		// Assert
		await Assert.That(result.Error is OrderHasNoLines).IsTrue();
		repository.SaveAsync(Any(), Any()).WasNeverCalled();
	}

	[Test]
	public async Task CancelAsync_GivenAnUnknownOrder_ReturnsNotFound(CancellationToken cancellationToken)
	{
		// Arrange
		var repository = Mock.Of<IOrderRepository>();
		repository.FindAsync(Any(), Any()).Returns((Order?)null);
		OrderService service = new(repository.Object);
		var id = OrderId.New();

		// Act
		var result = await service.CancelAsync(id, "reason", cancellationToken);

		// Assert
		await Assert.That(result.Error is OrderNotFound { Id: var missing } && missing == id).IsTrue();
	}

	[Test]
	public async Task CancelAsync_GivenAnOrderThatCannotBeCancelled_ReturnsTheDomainError(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		// The domain's error reaches the caller through the included union, not wrapped in another type.
		var cancelled = TestBuilder.Order().Cancel("already").Value;
		var repository = Mock.Of<IOrderRepository>();
		repository.FindAsync(Any(), Any()).Returns(cancelled);
		OrderService service = new(repository.Object);

		// Act
		var result = await service.CancelAsync(cancelled.Id, "again", cancellationToken);

		// Assert
		// An included union is matched in two steps: the included union, then its case.
		await Assert.That(result.Error is OrderError inner && inner is OrderNotCancellable).IsTrue();
		repository.SaveAsync(Any(), Any()).WasNeverCalled();
	}
}
