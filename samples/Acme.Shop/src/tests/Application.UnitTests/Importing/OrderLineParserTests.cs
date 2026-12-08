using Acme.Shop.Domain.Orders;

namespace Acme.Shop.Application.Importing;

/// <summary>Tests for <see cref="OrderLineParser"/>.</summary>
public sealed class OrderLineParserTests
{
	[Test]
	public async Task Parse_GivenAWellFormedLine_ReturnsTheOrderLine()
	{
		// Arrange
		// Act
		var parsed = OrderLineParser.Parse("widget,3,4.50", 1);

		// Assert
		await Assert.That(parsed is OrderLine { Sku: "widget", Quantity: 3, UnitPrice: 4.50m }).IsTrue();
	}

	[Test]
	[Arguments("widget,3", LineRejection.WrongFieldCount)]
	[Arguments("widget,three,4.50", LineRejection.BadQuantity)]
	[Arguments("widget,0,4.50", LineRejection.BadQuantity)]
	[Arguments("widget,3,free", LineRejection.BadPrice)]
	public async Task Parse_GivenAMalformedLine_ReturnsTheRejection(string line, LineRejection reason)
	{
		// Arrange
		// Act
		var parsed = OrderLineParser.Parse(line, 7);

		// Assert
		await Assert.That(parsed is LineRejected { LineNumber: 7 } rejected && rejected.Reason == reason).IsTrue();
	}

	[Test]
	public async Task CountRejected_GivenManyLines_AllocatesNothingPerLineForTheUnion()
	{
		// Arrange
		// Rejected lines only: an accepted line allocates its SKU string, which is the domain's cost, not the
		// union's. What is measured is producing and matching LineParse for every line.
		string[] lines = [.. Enumerable.Repeat("widget,three,4.50", 10_000)];
		OrderLineParser.CountRejected(lines); // warm up: JIT and any first-call allocation
		var before = GC.GetAllocatedBytesForCurrentThread();

		// Act
		var rejected = OrderLineParser.CountRejected(lines);
		var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

		// Assert
		// A keyword union would box each LineRejected - at least 24 bytes a line, 240 KB here. The
		// generated union stores its cases in typed fields, so the loop allocates nothing.
		await Assert.That(rejected).IsEqualTo(lines.Length);
		await Assert.That(allocated).IsEqualTo(0L);
	}
}
