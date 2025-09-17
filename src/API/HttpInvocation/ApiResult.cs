using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json.Serialization;

namespace API.HttpInvocation;

public abstract class ApiResult
{
    [JsonIgnore]
    [MemberNotNullWhen(true, nameof(ErrorMessage))]
    public virtual bool Error { get; set; }
    public string? ErrorMessage { get; set; }
    public HttpStatusCode StatusCode { get; set; }
}
