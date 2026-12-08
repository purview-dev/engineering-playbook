using Acme.Shop.Application.Orders;
using Acme.Shop.Persistence.Orders;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Shop.Composition;

/// <summary>Registers the shop's use cases and their implementations, for every host that runs them.</summary>
public static class ShopServiceCollectionExtensions
{
	/// <summary>Adds the order use cases and the in-memory order store.</summary>
	/// <param name="services">The service collection.</param>
	/// <returns>The same collection, for chaining.</returns>
	public static IServiceCollection AddShop(this IServiceCollection services)
	{
		services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
		services.AddSingleton<OrderService>();
		return services;
	}
}
