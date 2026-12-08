using Acme.Shop.Domain.Orders;
using Purview.Unions;

namespace Acme.Shop.Application.Importing;

/// <summary>What one line of an order import became: an order line, or a rejection.</summary>
/// <remarks>
/// One of these is created for every line of every import, so it is a generated union rather than the
/// <see langword="union"/> keyword. The keyword stores its value as <see cref="object"/> and would box
/// both cases - they are value types - on every line. <c>[GenerateUnion]</c> emits typed storage and
/// <c>TryGetValue</c>, so constructing it, <see langword="is"/> and <see langword="switch"/> do not
/// allocate. <c>OrderLineParserTests</c> proves it.
/// </remarks>
[GenerateUnion(typeof(OrderLine), typeof(LineRejected))]
public readonly partial struct LineParse;

/// <summary>A line that could not be read as an order line.</summary>
/// <param name="LineNumber">The 1-based line number.</param>
/// <param name="Reason">What was wrong with it.</param>
public readonly record struct LineRejected(int LineNumber, LineRejection Reason);

/// <summary>Why a line was rejected. Names with no data, so an <see langword="enum"/>.</summary>
public enum LineRejection
{
	/// <summary>The line does not have three comma-separated fields.</summary>
	WrongFieldCount,

	/// <summary>The quantity is not a positive whole number.</summary>
	BadQuantity,

	/// <summary>The price is not a non-negative decimal.</summary>
	BadPrice,
}
