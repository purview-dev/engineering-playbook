using Acme.Shop.Composition;
using Acme.Shop.Worker.Importing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddShop();
builder.Services.AddImportTelemetry();
builder.Services.AddSingleton<OrderImport>();

using var host = builder.Build();
var path = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "orders.csv");
await host.Services.GetRequiredService<OrderImport>().RunAsync("Acme Sample Customer", path, CancellationToken.None);
