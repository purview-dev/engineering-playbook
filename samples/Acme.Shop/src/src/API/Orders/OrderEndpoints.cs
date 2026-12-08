using Acme.Shop.Application.Orders;
using Acme.Shop.Domain.Orders;
using Acme.Shop.Orders;
using Microsoft.AspNetCore.Http.HttpResults;
using Purview.Results;

namespace Acme.Shop.API.Orders;

/// <summary>The order endpoints, and the mapping between the wire and the domain.</summary>
/// <remarks>
/// This is the boundary where a result becomes a response. Every switch below is over a closed set and
/// has no discard arm, so a new error case or a new status fails the build here until it is given a
/// response, instead of falling through to a 500.
/// </remarks>
static class OrderEndpoints
{
	/// <summary>Maps the order endpoints.</summary>
	/// <param name="endpoints">The route builder.</param>
	/// <returns>The same builder, for chaining.</returns>
	public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
	{
		var orders = endpoints.MapGroup("/orders");
		orders.MapPost("/", PlaceAsync);
		orders.MapPost("/{id:guid}/cancel", CancelAsync);
		return endpoints;
	}

	/// <summary>Places an order.</summary>
	/// <param name="request">The order.</param>
	/// <param name="service">The use case.</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	/// <returns>201 with the order, or 422 with why it could not be placed.</returns>
	static async Task<Results<Created<OrderResponse>, UnprocessableEntity<ProblemDetailsBody>>> PlaceAsync(
		PlaceOrderRequest request,
		OrderService service,
		CancellationToken cancellationToken
	)
	{
		OrderLine[] lines = [.. request.Lines.Select(line => new OrderLine(line.Sku, line.Quantity, line.UnitPrice))];
		var placed = await service.PlaceAsync(request.Customer, lines, cancellationToken);

		return placed.TryGetValue(out var order)
			? TypedResults.Created($"/orders/{order.Id}", ToResponse(order))
			: TypedResults.UnprocessableEntity(Problem(placed.Error));
	}

	/// <summary>Cancels an order.</summary>
	/// <param name="id">The order.</param>
	/// <param name="reason">Why, from the query string.</param>
	/// <param name="service">The use case.</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	/// <returns>200 with the order, 404 when there is none, or 409 when it cannot be cancelled.</returns>
	static async Task<Results<Ok<OrderResponse>, NotFound, Conflict<ProblemDetailsBody>>> CancelAsync(
		Guid id,
		string? reason,
		OrderService service,
		CancellationToken cancellationToken
	)
	{
		var cancelled = await service.CancelAsync(new OrderId(id), reason ?? "cancelled by request", cancellationToken);
		if (cancelled.TryGetValue(out var order))
		{
			return TypedResults.Ok(ToResponse(order));
		}

		return cancelled.Error switch
		{
			OrderNotFound => TypedResults.NotFound(),
			OrderError error => TypedResults.Conflict(Problem(error)),
		};
	}

	/// <summary>The wire shape of an order.</summary>
	/// <param name="order">The order.</param>
	/// <returns>The response.</returns>
	static OrderResponse ToResponse(Order order) =>
		new(order.Id.Value, order.Customer, StatusName(order.Status), order.Total);

	/// <summary>A status as the name the contract documents.</summary>
	/// <param name="status">The status.</param>
	/// <returns>The name.</returns>
	static string StatusName(OrderStatus status) =>
		status switch
		{
			Placed => "placed",
			Paid => "paid",
			Shipped => "shipped",
			Cancelled => "cancelled",
		};

	/// <summary>A problem body for an order error.</summary>
	/// <param name="error">The error.</param>
	/// <returns>The body.</returns>
	static ProblemDetailsBody Problem(OrderError error) =>
		error switch
		{
			OrderCustomerMissing => new("customer-missing", "The order names no customer."),
			OrderHasNoLines => new("no-lines", "The order has no lines."),
			OrderNotCancellable notCancellable => new(
				"not-cancellable",
				$"An order that is {StatusName(notCancellable.Status)} cannot be cancelled."
			),
		};
}

/// <summary>A minimal problem body: a stable code a client can switch on, and a sentence for a person.</summary>
/// <param name="Code">The stable code.</param>
/// <param name="Detail">The explanation.</param>
sealed record ProblemDetailsBody(string Code, string Detail);
