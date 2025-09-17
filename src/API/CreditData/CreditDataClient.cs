using API.HttpInvocation;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace API.CreditData;

public sealed class CreditDataClient
{
    private static class Route
    {
        public const string PersonalDetails = "credit-data/personal-details/{0}";
        public const string Debt = "credit-data/debt/{0}";
        public const string AssessedIncome = "credit-data/assessed-income/{0}";
    }

    public sealed class AssessedIncome : ApiResult
    {
        [JsonPropertyName("assessed_income")]
        public decimal? Value { get; init; }

        [MemberNotNullWhen(false, nameof(Value))]
        public override bool Error
        {
            get => base.Error;
            set => base.Error = value;
        }
    }

    public sealed class Debt : ApiResult
    {
        public decimal? BalanceOfDebt { get; init; }
        public bool? Complaints { get; init; }

        [MemberNotNullWhen(false, nameof(BalanceOfDebt))]
        [MemberNotNullWhen(false, nameof(Complaints))]
        public override bool Error
        {
            get => base.Error;
            set => base.Error = value;
        }
    }

    public sealed class PersonalDetails : ApiResult
    {
        public string? Address { get; init; }
        public string? FirstName { get; init; }
        public string? LastName { get; init; }

        [MemberNotNullWhen(false, nameof(Address))]
        [MemberNotNullWhen(false, nameof(FirstName))]
        [MemberNotNullWhen(false, nameof(LastName))]
        public override bool Error
        {
            get => base.Error;
            set => base.Error = value;
        }
    }

    private readonly HttpClient _httpClient;
    private readonly static JsonSerializerOptions s_jsonSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public CreditDataClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<PersonalDetails> GetPersonalDetailsAsync(string socialSecurityNumber, CancellationToken cancellationToken)
    {
        return ApiClient.HandleRequest(async () => await _httpClient.GetFromJsonAsync<PersonalDetails>(
            string.Format(Route.PersonalDetails, socialSecurityNumber),
            s_jsonSerializerOptions,
            cancellationToken));
    }

    public Task<Debt> GetDebtAsync(string socialSecurityNumber, CancellationToken cancellationToken)
    {
        return ApiClient.HandleRequest(async () => await _httpClient.GetFromJsonAsync<Debt>(
            string.Format(Route.Debt, socialSecurityNumber),
            s_jsonSerializerOptions,
            cancellationToken));
    }

    public Task<AssessedIncome> GetAssessedIncomeAsync(string socialSecurityNumber, CancellationToken cancellationToken)
    {
        return ApiClient.HandleRequest(async () => await _httpClient.GetFromJsonAsync<AssessedIncome>(
            string.Format(Route.AssessedIncome, socialSecurityNumber),
            s_jsonSerializerOptions,
            cancellationToken));
    }
}
