using System.Diagnostics;
using System.Text.Json.Serialization;
using QuickBite.Api.ErrorHandling;
using QuickBite.Api.Startup;
using QuickBite.Application;
using QuickBite.Application.Common;
using QuickBite.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---- Services (the "what exists" list; order here does not matter) ----

// The clock. Injected instead of calling DateTime.UtcNow so tests can freeze time.
builder.Services.AddSingleton(TimeProvider.System);

// Delivery fee and threshold come from configuration and are checked at start-up (US-10 AC8).
builder.Services.AddOptions<DeliveryFeeOptions>()
    .Bind(builder.Configuration.GetSection(DeliveryFeeOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddApplication();                          // use-case handlers
builder.Services.AddInfrastructure(builder.Configuration);  // EF Core + PostgreSQL + repositories + queries

// Every error response is RFC 9457 ProblemDetails and carries a traceId to find it in the logs.
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<QuickBiteExceptionHandler>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()); // "Preparing", not 1
        options.AllowInputFormatterExceptionMessages = false; // bad JSON -> generic message, no .NET type names leaked
    });

builder.Services.AddOpenApi();

var app = builder.Build();

await app.InitialiseDatabaseAsync();

// ---- Pipeline (ORDER MATTERS: each request goes down this list and the response comes back up) ----

app.UseExceptionHandler();  // first, so it catches exceptions from everything below it
app.UseStatusCodePages();   // bare 404/405 from routing also become ProblemDetails

app.MapOpenApi();
app.MapScalarApiReference(); // interactive API docs at /scalar
app.MapControllers();

app.Run();
