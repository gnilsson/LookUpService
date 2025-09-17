using API.Endpoints;

namespace API.ServiceConfiguration;

public static class EndpointWebApplicationExtensions
{
    public static WebApplication MapEndpoints(this WebApplication app)
    {
        var creditData = app.MapGroup(Routing.Group.CreditData);

        creditData.MapGet("{ssn}", async (string ssn, GetCreditDataBySsn.Endpoint endpoint, HttpContext context, CancellationToken cancellationToken) =>
        {
            return await endpoint.HandleAsync(new GetCreditDataBySsn.Request { SocialSecurityNumber = ssn }, cancellationToken);
        }).WithName(Routing.Endpoint.GetCreditDataBySsn).WithSummary("Return aggregated credit data.");

        return app;
    }
}
