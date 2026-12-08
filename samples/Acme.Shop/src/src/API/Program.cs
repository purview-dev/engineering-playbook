using Acme.Shop.API.Orders;
using Acme.Shop.Composition;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddShop();

var app = builder.Build();
app.MapOrderEndpoints();
await app.RunAsync();
