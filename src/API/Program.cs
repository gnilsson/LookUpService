using API.CreditData;
using API.DistributedCaching;
using API.ExceptionHandling;
using API.HttpInvocation;
using API.ServiceConfiguration;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.OpenApi.Models;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_0;
});

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Lookup Service API", Version = "1.0.0" });
});

builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
});

builder.Services.AddScoped<ExceptionHandler>();

builder.Services.AddHealthChecks();

builder.Services.AddTransient<LoggingDelegatingHandler>();

builder.Services.AddHttpClient<CreditDataClient>((sp, client) =>
{
    var creditDataApiAddress = builder.Configuration.GetValue<string>("CreditDataApi:Address");
    ArgumentNullException.ThrowIfNullOrEmpty(creditDataApiAddress);

    client.BaseAddress = new Uri(creditDataApiAddress);
}).AddHttpMessageHandler<LoggingDelegatingHandler>();

builder.Services.AddHybridCache(options =>
{
    options.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        // note: L1 cache will expire after 2 minutes and then proceed to fetch from L2 cache
        LocalCacheExpiration = DefaultCacheTimers.LocalExpiration,
        Expiration = DefaultCacheTimers.AbsoluteExpiration,
    };
});

builder.Services.AddDistributedCache(builder.Configuration);

builder.Services.AddHostedService<CacheInvalidationService>();

builder.Services.AddEndpoints();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapHealthChecks("/ping")
   .WithSummary("Healhcheck to make sure the service is up.")
   .WithOpenApi(op => {
       op.Responses["200"] = new OpenApiResponse
       {
           Description = "The service is up and running."
       };
       return op;
   });

app.UseMiddlewares();

app.MapEndpoints();

app.Run();

public partial class Program { }
