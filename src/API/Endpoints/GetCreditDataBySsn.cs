using API.CreditData;
using API.ExceptionHandling;
using System.Net;

namespace API.Endpoints;

public static class GetCreditDataBySsn
{
    public sealed class Request
    {
        public required string SocialSecurityNumber { get; init; }
    }

    public sealed class Response
    {
        public required string Address { get; init; }
        public required string FirstName { get; init; }
        public required string LastName { get; init; }
        public required decimal? BalanceOfDebt { get; init; }
        public required bool? Complaints { get; init; }
        public required decimal? AssessedIncome { get; init; }
    }

    public sealed class Endpoint
    {
        private readonly CreditDataClient _creditDataClient;

        public Endpoint(CreditDataClient creditDataClient)
        {
            _creditDataClient = creditDataClient;
        }

        public async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
        {
            var personalDetails = await _creditDataClient.GetPersonalDetailsAsync(request.SocialSecurityNumber, cancellationToken);

            if (personalDetails.Error)
            {
                if (personalDetails.StatusCode is HttpStatusCode.NotFound) return Results.NotFound();

                return Results.InternalServerError(new ErrorResponse
                {
                    StatusMessage = "Internal Server Error",
                    Information = "Unexpected error occured while processing external requests.",
                });
            }

            var debtTask = _creditDataClient.GetDebtAsync(request.SocialSecurityNumber, cancellationToken);
            var assessedIncomeTask = _creditDataClient.GetAssessedIncomeAsync(request.SocialSecurityNumber, cancellationToken);

            await Task.WhenAll(debtTask, assessedIncomeTask);

            var debt = debtTask.Result;
            var assessedIncome = assessedIncomeTask.Result;
            // note: The response items from debt and assessed income are both null if they are not found or an error has occured.
            //       If needed we could add an error message to the response to indicate if there was an error or if the data is missing.

            return Results.Ok(new Response()
            {
                Address = personalDetails.Address,
                FirstName = personalDetails.FirstName,
                LastName = personalDetails.LastName,
                BalanceOfDebt = debt?.BalanceOfDebt,
                Complaints = debt?.Complaints,
                AssessedIncome = assessedIncome?.Value,
            });
        }
    }
}
