using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Tests;

public sealed class LookUpServiceTests : IClassFixture<E2ETestsFixture>
{
    private sealed class CreditDataResponse
    {
        [JsonPropertyName("first_name")]
        public string FirstName { get; set; } = default!;
        [JsonPropertyName("last_name")]
        public string LastName { get; set; } = default!;
        [JsonPropertyName("address")]
        public string Address { get; set; } = default!;
        [JsonPropertyName("assessed_income")]
        public int AssessedIncome { get; set; }
        [JsonPropertyName("balance_of_debt")]
        public int BalanceOfDebt { get; set; }
        [JsonPropertyName("complaints")]
        public bool Complaints { get; set; }
    }

    private readonly HttpClient _client;

    public LookUpServiceTests(E2ETestsFixture fixture)
    {
        _client = fixture.Client;
    }

    [Fact]
    public async Task Provides_a_functional_healthcheck()
    {
        var response = await _client.GetAsync("/ping");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Can_correctly_aggregate_and_return_Emmas_credit_data()
    {
        var response = await _client.GetAsync("/credit-data/424-11-9327");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var data = await response.Content.ReadFromJsonAsync<CreditDataResponse>();
        data.Should().NotBeNull();

        data.FirstName.Should().Be("Emma");
        data.LastName.Should().Be("Gautrey");
        data.Address.Should().MatchRegex(@"\d{1,4} Westend Terrace$");
        data.AssessedIncome.Should().Be(60668);
        data.BalanceOfDebt.Should().Be(11585);
        data.Complaints.Should().BeTrue();
    }

    [Fact]
    public async Task Can_correctly_aggregate_and_return_Billys_credit_data()
    {
        var response = await _client.GetAsync("/credit-data/553-25-8346");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var data = await response.Content.ReadFromJsonAsync<CreditDataResponse>();
        data.Should().NotBeNull();

        data.FirstName.Should().Be("Billy");
        data.LastName.Should().Be("Brinegar");
        data.Address.Should().MatchRegex(@"\d{1,4} Providence Lane La Puente, CA 91744$");
        data.AssessedIncome.Should().Be(89437);
        data.BalanceOfDebt.Should().Be(178);
        data.Complaints.Should().BeFalse();
    }

    [Fact]
    public async Task Can_correctly_aggregate_and_return_Gails_credit_data()
    {
        var response = await _client.GetAsync("/credit-data/287-54-7823");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var data = await response.Content.ReadFromJsonAsync<CreditDataResponse>();
        data.Should().NotBeNull();

        data.FirstName.Should().Be("Gail");
        data.LastName.Should().Be("Shick");
        data.Address.Should().MatchRegex(@"\d{1,4} Rainbow Drive Canton, OH 44702$");
        data.AssessedIncome.Should().Be(42301);
        data.BalanceOfDebt.Should().Be(23087);
        data.Complaints.Should().BeTrue();
    }

    [Fact]
    public async Task Can_handle_requests_for_non_existent_SSNs()
    {
        var response = await _client.GetAsync("/credit-data/000-00-0000");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Repeated_requests_should_give_same_response_body_thanks_to_caching()
    {
        var response1 = await _client.GetAsync("/credit-data/424-11-9327");
        response1.StatusCode.Should().Be(HttpStatusCode.OK);

        var data1 = await response1.Content.ReadFromJsonAsync<CreditDataResponse>();
        data1.Should().NotBeNull();

        var response2 = await _client.GetAsync("/credit-data/424-11-9327");
        response2.StatusCode.Should().Be(HttpStatusCode.OK);

        var data2 = await response2.Content.ReadFromJsonAsync<CreditDataResponse>();
        data2.Should().NotBeNull();

        data1.Should().BeEquivalentTo(data2);
    }
}
