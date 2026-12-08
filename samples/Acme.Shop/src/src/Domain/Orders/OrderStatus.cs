namespace Acme.Shop.Domain.Orders;

/// <summary>Where an order is in its life.</summary>
/// <remarks>
/// A closed set of this domain's own types, so a C# 15 <see langword="closed"/> record: nothing outside
/// this assembly can add a status, and a switch over every case needs no discard. The cases are
/// top-level types in this file, because a public nested type is a build error under the SDK.
/// </remarks>
public closed record OrderStatus
{
	/// <summary>Whether an order in this status can still be cancelled.</summary>
	/// <remarks>No discard arm: a new status fails the build here until it says.</remarks>
	public bool IsCancellable =>
		this switch
		{
			Placed or Paid => true,
			Shipped or Cancelled => false,
		};
}

/// <summary>The order has been placed and not yet paid.</summary>
public sealed record Placed : OrderStatus;

/// <summary>The order has been paid.</summary>
/// <param name="At">When.</param>
public sealed record Paid(DateTimeOffset At) : OrderStatus;

/// <summary>The order has left the warehouse.</summary>
/// <param name="At">When.</param>
public sealed record Shipped(DateTimeOffset At) : OrderStatus;

/// <summary>The order was cancelled.</summary>
/// <param name="Reason">Why, in the words of whoever cancelled it.</param>
public sealed record Cancelled(string Reason) : OrderStatus;
