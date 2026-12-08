using System.Collections.Concurrent;
using Acme.Shop.Application.Orders;
using Acme.Shop.Domain.Orders;

namespace Acme.Shop.Persistence.Orders;

/// <summary>An in-memory <see cref="IOrderRepository"/>.</summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
	readonly ConcurrentDictionary<OrderId, Order> _orders = new();

	/// <inheritdoc />
	public Task<Order?> FindAsync(OrderId id, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		return Task.FromResult(_orders.GetValueOrDefault(id));
	}

	/// <inheritdoc />
	public Task SaveAsync(Order order, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(order);
		cancellationToken.ThrowIfCancellationRequested();

		_orders[order.Id] = order;
		return Task.CompletedTask;
	}
}
