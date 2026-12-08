using Acme.Shop.Domain.Orders;
using Purview.Results;

namespace Acme.Shop.Application.Orders;

/// <summary>Places and cancels orders.</summary>
/// <param name="repository">Where orders are kept.</param>
public sealed class OrderService(IOrderRepository repository)
{
	readonly IOrderRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));

	/// <summary>Places an order and stores it.</summary>
	/// <param name="customer">Who is placing it.</param>
	/// <param name="lines">What is in it.</param>
	/// <param name="cancellationToken">Cancels the operation.</param>
	/// <returns>The stored order, or why it could not be placed.</returns>
	public async Task<Result<Order, OrderError>> PlaceAsync(
		string? customer,
		IReadOnlyList<OrderLine> lines,
		CancellationToken cancellationToken
	)
	{
		var placed = Order.Place(customer, lines);
		if (placed.TryGetValue(out var order))
		{
			await _repository.SaveAsync(order, cancellationToken).ConfigureAwait(false);
		}

		return placed;
	}

	/// <summary>Cancels a stored order.</summary>
	/// <param name="id">The order.</param>
	/// <param name="reason">Why.</param>
	/// <param name="cancellationToken">Cancels the operation.</param>
	/// <returns>The cancelled order, or why it could not be cancelled.</returns>
	public async Task<Result<Order, CancelOrderError>> CancelAsync(
		OrderId id,
		string reason,
		CancellationToken cancellationToken
	)
	{
		var order = await _repository.FindAsync(id, cancellationToken).ConfigureAwait(false);
		if (order is null)
		{
			return new OrderNotFound(id).AsFailure<Order>();
		}

		var cancelled = order.Cancel(reason);
		if (!cancelled.TryGetValue(out var updated))
		{
			return CancelOrderError.Failure<Order>(cancelled.Error);
		}

		await _repository.SaveAsync(updated, cancellationToken).ConfigureAwait(false);
		return updated;
	}
}
