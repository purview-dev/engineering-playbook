using Acme.Shop.Application.Importing;
using Acme.Shop.Application.Orders;
using Acme.Shop.Domain.Orders;
using Purview.Results;

namespace Acme.Shop.Worker.Importing;

/// <summary>Reads a file of order lines and places one order from the lines it accepts.</summary>
/// <param name="service">The use case.</param>
/// <param name="telemetry">What the import reports.</param>
sealed class OrderImport(OrderService service, IImportTelemetry telemetry)
{
	/// <summary>Imports one file.</summary>
	/// <param name="customer">Who the order is for.</param>
	/// <param name="path">The file.</param>
	/// <param name="cancellationToken">Cancels the import.</param>
	/// <returns>A task that completes when the import has finished.</returns>
	public async Task RunAsync(string customer, string path, CancellationToken cancellationToken)
	{
		List<OrderLine> accepted = [];
		var lineNumber = 0;
		foreach (var line in await File.ReadAllLinesAsync(path, cancellationToken))
		{
			lineNumber++;

			// The per-line value is a generated union, so producing and matching it does not allocate. It
			// is matched with a switch *expression*: only an expression is checked for exhaustiveness
			// (CS8509), and a switch statement over a union is flagged by IDE0010 instead.
			var rejection = OrderLineParser.Parse(line, lineNumber) switch
			{
				OrderLine orderLine => Accept(orderLine),
				LineRejected rejected => rejected,
				null => null,
			};

			if (rejection is { } reported)
			{
				telemetry.LineRejected(reported.LineNumber, reported.Reason.ToString());
			}
		}

		var placed = await service.PlaceAsync(customer, accepted, cancellationToken);
		Report(placed);

		LineRejected? Accept(OrderLine orderLine)
		{
			accepted.Add(orderLine);
			return null;
		}
	}

	/// <summary>Reports what placing the order came to.</summary>
	/// <param name="placed">The outcome.</param>
	void Report(Result<Order, OrderError> placed) =>
		placed.Switch(
			order => telemetry.OrderPlaced(order.Id.Value, order.Lines.Count, order.Total),
			error =>
				telemetry.OrderNotPlaced(
					error switch
					{
						OrderCustomerMissing => "no customer",
						OrderHasNoLines => "no line was accepted",
						OrderNotCancellable => "unreachable for a new order",
					}
				)
		);
}
