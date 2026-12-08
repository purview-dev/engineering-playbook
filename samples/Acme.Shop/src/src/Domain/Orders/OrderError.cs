using Purview.Results;

namespace Acme.Shop.Domain.Orders;

/// <summary>Why an order could not be placed or changed.</summary>
/// <remarks>
/// Errors are created once per operation, so the <see langword="union"/> keyword is the right shape: it
/// boxes its value-type cases, and nothing here is created often enough for that to matter.
/// </remarks>
[GenerateResult]
public readonly union OrderError(OrderCustomerMissing, OrderHasNoLines, OrderNotCancellable);

/// <summary>The order names no customer.</summary>
public readonly record struct OrderCustomerMissing;

/// <summary>The order has no lines.</summary>
public readonly record struct OrderHasNoLines;

/// <summary>The order's status does not allow it to be cancelled.</summary>
/// <param name="Status">The status it is in.</param>
public readonly record struct OrderNotCancellable(OrderStatus Status);
