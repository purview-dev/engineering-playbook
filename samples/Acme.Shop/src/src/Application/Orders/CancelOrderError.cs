using Acme.Shop.Domain.Orders;
using Purview.Results;

namespace Acme.Shop.Application.Orders;

/// <summary>Why an order could not be cancelled.</summary>
/// <remarks>
/// It includes <see cref="OrderError"/> as a case rather than wrapping it in a record: an included union
/// is composition, so a caller's switch reaches the domain's cases directly and a new domain case is a
/// build error there too.
/// </remarks>
[GenerateResult]
public readonly union CancelOrderError(OrderNotFound, OrderError);

/// <summary>No order has this identity.</summary>
/// <param name="Id">The identity that was looked up.</param>
public readonly record struct OrderNotFound(OrderId Id);
