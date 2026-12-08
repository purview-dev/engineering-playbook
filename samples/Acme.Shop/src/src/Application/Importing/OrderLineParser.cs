using System.Globalization;
using Acme.Shop.Domain.Orders;

namespace Acme.Shop.Application.Importing;

/// <summary>Reads order lines from <c>sku,quantity,unitPrice</c> text, one line at a time.</summary>
public static class OrderLineParser
{
	/// <summary>Parses one line.</summary>
	/// <param name="line">The line, without its terminator.</param>
	/// <param name="lineNumber">Its 1-based number, for the rejection.</param>
	/// <returns>The order line, or why it was rejected.</returns>
	public static LineParse Parse(ReadOnlySpan<char> line, int lineNumber)
	{
		Span<Range> fields = stackalloc Range[4];
		if (line.Split(fields, ',') != 3)
		{
			return new LineRejected(lineNumber, LineRejection.WrongFieldCount);
		}

		if (
			!int.TryParse(line[fields[1]], NumberStyles.None, CultureInfo.InvariantCulture, out var quantity)
			|| quantity <= 0
		)
		{
			return new LineRejected(lineNumber, LineRejection.BadQuantity);
		}

		if (
			!decimal.TryParse(
				line[fields[2]],
				NumberStyles.AllowDecimalPoint,
				CultureInfo.InvariantCulture,
				out var price
			)
		)
		{
			return new LineRejected(lineNumber, LineRejection.BadPrice);
		}

		return new OrderLine(line[fields[0]].Trim().ToString(), quantity, price);
	}

	/// <summary>Counts the rejected lines without keeping them - the loop that must not allocate per line.</summary>
	/// <param name="lines">The lines.</param>
	/// <returns>How many were rejected.</returns>
	public static int CountRejected(IReadOnlyList<string> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);

		var rejected = 0;
		for (var index = 0; index < lines.Count; index++)
		{
			if (Parse(lines[index], index + 1) is LineRejected)
			{
				rejected++;
			}
		}

		return rejected;
	}
}
