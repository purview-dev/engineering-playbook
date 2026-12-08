using System.Net;
using Acme.Shop.Orders;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Acme.Shop.API.Orders;

/// <summary>Tests for the order endpoints, through the real host in memory.</summary>
public sealed class OrderEndpointsTests
{
	[Test]
	public async Task Place_GivenAValidOrder_Returns201WithTheOrder(CancellationToken cancellationToken)
	{
		// Arrange
		await using WebApplicationFactory<Program> factory = new();
		using var client = factory.CreateClient();
		PlaceOrderRequest request = new("Acme Ltd", [new OrderLineDto("widget", 2, 5m)]);

		// Act
		using var response = await client.PostAsJsonAsync("/orders", request, cancellationToken);
		var order = await response.Content.ReadFromJsonAsync<OrderResponse>(cancellationToken);

		// Assert
		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Created);
		await Assert.That(order!.Status).IsEqualTo("placed");
		await Assert.That(order.Total).IsEqualTo(10m);
	}

	[Test]
	public async Task Place_GivenNoLines_Returns422WithAStableCode(CancellationToken cancellationToken)
	{
		// Arrange
		await using WebApplicationFactory<Program> factory = new();
		using var client = factory.CreateClient();

		// Act
		using var response = await client.PostAsJsonAsync(
			"/orders",
			new PlaceOrderRequest("Acme Ltd", []),
			cancellationToken
		);
		var body = await response.Content.ReadAsStringAsync(cancellationToken);

		// Assert
		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.UnprocessableEntity);
		await Assert.That(body).Contains("no-lines");
	}

	[Test]
	public async Task Cancel_GivenAnUnknownOrder_Returns404(CancellationToken cancellationToken)
	{
		// Arrange
		await using WebApplicationFactory<Program> factory = new();
		using var client = factory.CreateClient();

		// Act
		using var response = await client.PostAsync(
			new Uri($"/orders/{Guid.CreateVersion7()}/cancel", UriKind.Relative),
			null,
			cancellationToken
		);

		// Assert
		await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
	}

	[Test]
	public async Task Cancel_GivenACancelledOrder_Returns409(CancellationToken cancellationToken)
	{
		// Arrange
		await using WebApplicationFactory<Program> factory = new();
		using var client = factory.CreateClient();
		using var placed = await client.PostAsJsonAsync(
			"/orders",
			new PlaceOrderRequest("Acme Ltd", [new OrderLineDto("widget", 1, 1m)]),
			cancellationToken
		);
		var order = await placed.Content.ReadFromJsonAsync<OrderResponse>(cancellationToken);
		using var first = await client.PostAsync(
			new Uri($"/orders/{order!.Id}/cancel", UriKind.Relative),
			null,
			cancellationToken
		);

		// Act
		using var second = await client.PostAsync(
			new Uri($"/orders/{order.Id}/cancel", UriKind.Relative),
			null,
			cancellationToken
		);
		var body = await second.Content.ReadAsStringAsync(cancellationToken);

		// Assert
		await Assert.That(first.StatusCode).IsEqualTo(HttpStatusCode.OK);
		await Assert.That(second.StatusCode).IsEqualTo(HttpStatusCode.Conflict);
		await Assert.That(body).Contains("not-cancellable");
	}
}
