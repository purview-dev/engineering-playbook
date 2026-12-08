using Purview.Results;

namespace Acme.Shop.Domain.Orders;

/// <summary>An order: who placed it, what is in it, and where it is.</summary>
public sealed record Order
{
	Order(OrderId id, string customer, IReadOnlyList<OrderLine> lines, OrderStatus status)
	{
		Id = id;
		Customer = customer;
		Lines = lines;
		Status = status;
	}

	/// <summary>The order's identity.</summary>
	public OrderId Id { get; }

	/// <summary>Who placed it.</summary>
	public string Customer { get; }

	/// <summary>What is in it.</summary>
	public IReadOnlyList<OrderLine> Lines { get; }

	/// <summary>Where it is in its life.</summary>
	public OrderStatus Status { get; }

	/// <summary>The sum of the lines.</summary>
	public decimal Total => Lines.Sum(line => line.Total);

	/// <summary>Places a new order.</summary>
	/// <param name="customer">Who is placing it.</param>
	/// <param name="lines">What is in it.</param>
	/// <returns>The order, or why it cannot be placed.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="lines"/> is <see langword="null"/>.</exception>
	public static Result<Order, OrderError> Place(string? customer, IReadOnlyList<OrderLine> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);

		if (string.IsNullOrWhiteSpace(customer))
		{
			return new OrderCustomerMissing().AsFailure<Order>();
		}

		if (lines.Count == 0)
		{
			return new OrderHasNoLines().AsFailure<Order>();
		}

		return new Order(OrderId.New(), customer.Trim(), [.. lines], new Placed());
	}

	/// <summary>Cancels the order, if its status allows it.</summary>
	/// <param name="reason">Why.</param>
	/// <returns>The cancelled order, or why it cannot be cancelled.</returns>
	public Result<Order, OrderError> Cancel(string reason) =>
		Status.IsCancellable
			? new Order(Id, Customer, Lines, new Cancelled(reason))
			: new OrderNotCancellable(Status).AsFailure<Order>();
}
