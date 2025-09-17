namespace API.HttpInvocation;

public static class ApiClient
{
    public static async Task<TResult> HandleRequest<TResult>(Func<Task<TResult?>> request) where TResult : ApiResult, new()
    {
        try
        {
            var result = await request();

            if (result is not null) return result;

            return new TResult
            {
                Error = true,
                ErrorMessage = "Empty HTTP result"
            };
        }
        catch (HttpRequestException ex)
        {
            return new TResult
            {
                Error = true,
                ErrorMessage = ex.Message,
                StatusCode = ex.StatusCode ?? 0,
            };
        }
    }
}
