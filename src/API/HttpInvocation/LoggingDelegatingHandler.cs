namespace API.HttpInvocation;

public sealed class LoggingDelegatingHandler : DelegatingHandler
{
    private readonly ILogger<LoggingDelegatingHandler> _logger;
    private const string SendingHttpRequestLog = "Sending http request to: {RequestUri}";
    private const string FailedHttpRequestLog = "Failed http request to: {RequestUri}";

    public LoggingDelegatingHandler(ILogger<LoggingDelegatingHandler> logger)
    {
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(SendingHttpRequestLog, request.RequestUri);

        var response = await base.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(FailedHttpRequestLog, request.RequestUri);
        }

        return response;
    }
}
