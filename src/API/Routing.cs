namespace API;

public static class Routing
{
    public readonly static Dictionary<string, string> ResponseCachingEndpoints = new()
    {
        [nameof(Group.CreditData)] = Group.CreditData,
    };

    public static class Group
    {
        public const string CreditData = "credit-data";
    }

    public static class Endpoint
    {
        public const string GetCreditDataBySsn = nameof(Endpoints.GetCreditDataBySsn);
    }

    public static class Parameter
    {
        public const string SSN = "ssn";
    }
}
