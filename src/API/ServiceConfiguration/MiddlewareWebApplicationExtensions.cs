using API.ExceptionHandling;
using API.ResponseCaching;

namespace API.ServiceConfiguration;

public static class MiddlewareWebApplicationExtensions
{
    public static WebApplication UseMiddlewares(this WebApplication app)
    {
        app.UseExceptionHandler(errApp =>
        {
            errApp.Run(async context =>
            {
                await using var scope = errApp.ApplicationServices.CreateAsyncScope();
                var exceptionHandler = scope.ServiceProvider.GetRequiredService<ExceptionHandler>();

                await exceptionHandler.HandleExceptionAsync(context);
            });
        });

        app.UseWhen(context =>
        {
            var lastRouteValue = context.Request.RouteValues.LastOrDefault();
            if (lastRouteValue.Value is null) return false;

            var pathValues = context.Request.Path.Value?.Split('/');
            if (pathValues is null or { Length: < 2 }) return false;

            // note: This code takes into account if our endpoint url changes in the start such as when adding /v1/ or /api/
            var endpointGroup = pathValues[^2];

            return lastRouteValue is { Key: Routing.Parameter.SSN, Value: not null }
            && endpointGroup is not null
            && Routing.ResponseCachingEndpoints.ContainsValue(endpointGroup);

        }, appBuilder =>
        {
            appBuilder.UseMiddleware<ResponseCachingMiddleware>();
        });

        return app;
    }
}
