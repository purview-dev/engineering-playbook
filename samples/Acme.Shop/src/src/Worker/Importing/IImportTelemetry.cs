using Purview.Telemetry;

namespace Acme.Shop.Worker.Importing;

/// <summary>What the order import reports.</summary>
/// <remarks>
/// Instrumentation is a source-generated interface, never a direct <c>ILogger</c> call: the template is
/// written once, here, and the generated registration is <c>AddImportTelemetry()</c>.
/// </remarks>
[Logger]
interface IImportTelemetry
{
	/// <summary>Reports a line the import rejected.</summary>
	/// <param name="lineNumber">The 1-based line number.</param>
	/// <param name="reason">Why.</param>
	[Warning("Line {LineNumber} was rejected: {Reason}")]
	void LineRejected(int lineNumber, string reason);

	/// <summary>Reports the order the import placed.</summary>
	/// <param name="orderId">The order.</param>
	/// <param name="lines">How many lines it has.</param>
	/// <param name="total">Its total.</param>
	[Info("Order {OrderId} placed with {Lines} lines, total {Total}")]
	void OrderPlaced(Guid orderId, int lines, decimal total);

	/// <summary>Reports that the import placed no order, and why.</summary>
	/// <param name="reason">Why.</param>
	[Warning("No order was placed: {Reason}")]
	void OrderNotPlaced(string reason);
}
