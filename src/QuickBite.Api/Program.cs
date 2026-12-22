using QuickBite.Api.Startup;
using QuickBite.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

await app.InitialiseDatabaseAsync();

app.MapOpenApi();
app.MapControllers();

app.Run();
