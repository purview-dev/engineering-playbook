using Acme.Shop.Domain.Orders;

namespace Acme.Shop.Application.Orders;

/// <summary>Where orders are kept. Owned here, implemented by Persistence.</summary>
public interface IOrderRepository
{
	/// <summary>Finds an order.</summary>
	/// <param name="id">The order's identity.</param>
	/// <param name="cancellationToken">Cancels the read.</param>
	/// <returns>The order, or <see langword="null"/> when there is none.</returns>
	Task<Order?> FindAsync(OrderId id, CancellationToken cancellationToken);

	/// <summary>Stores an order, replacing any with the same identity.</summary>
	/// <param name="order">The order.</param>
	/// <param name="cancellationToken">Cancels the write.</param>
	/// <returns>A task that completes when it is stored.</returns>
	Task SaveAsync(Order order, CancellationToken cancellationToken);
}
