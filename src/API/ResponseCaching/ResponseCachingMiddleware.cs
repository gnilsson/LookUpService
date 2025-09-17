using Microsoft.Extensions.Caching.Hybrid;
using System.Net.Mime;

namespace API.ResponseCaching;

public sealed class ResponseCachingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly HybridCache _cache;

    public ResponseCachingMiddleware(RequestDelegate next, HybridCache cache)
    {
        _next = next;
        _cache = cache;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var cancellationToken = context.RequestAborted;

        // note: We have already validated that the path value is not null in the middleware filter
        var pathValues = context.Request.Path.Value!.Split('/');
        var cacheKey = $"{pathValues[^2]}:{context.Request.RouteValues.Last().Value}";

        var cachedResponse = await _cache.GetOrCreateAsync(cacheKey, async ct =>
        {
            ct.ThrowIfCancellationRequested();

            var originalBody = context.Response.Body;
            await using var cachingStream = new MemoryStream();
            context.Response.Body = cachingStream;

            try
            {
                await _next(context);
            }
            finally
            {
                context.Response.Body = originalBody;
            }

            cachingStream.Seek(0, SeekOrigin.Begin);
            return await new StreamReader(cachingStream).ReadToEndAsync(CancellationToken.None);
        },
         cancellationToken: cancellationToken);

        if (!context.Response.HasStarted)
        {
            context.Response.ContentType = MediaTypeNames.Application.Json;
            await context.Response.WriteAsync(cachedResponse, cancellationToken);
        }
    }
}
