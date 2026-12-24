using EngineeringLab.Application.Settlement;
using EngineeringLab.Domain.Settlement;
using EngineeringLab.Infrastructure.Persistence;

namespace EngineeringLab.Api.Settlement;

public static class SettlementEndpoints
{
    public static IEndpointRouteBuilder MapSettlementEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost("/settlement-runs", async (SettleHourRequest request, SettlementRunService service, CancellationToken ct) =>
        {
            try
            {
                var hour = await service.SettleHourAsync(
                    new SettleHourCommand(
                        request.AccountId,
                        request.NodeId,
                        request.DeliveryHour,
                        request.Trades,
                        request.DaPrice,
                        request.RtPrice,
                        request.MeterIntervals,
                        request.RtIntervalPrices),
                    ct);
                return Results.Created($"/settlement-runs/{hour.Id}", SettlementHourResponse.From(hour));
            }
            catch (InvalidSettlementInputException ex)
            {
                return Results.Problem(detail: ex.Message, title: "The inputs cannot be settled", statusCode: StatusCodes.Status422UnprocessableEntity);
            }
            catch (HourAlreadySettledException ex)
            {
                return Results.Problem(detail: ex.Message, title: "Already settled", statusCode: StatusCodes.Status409Conflict);
            }
        }).WithName("SettleHour");

        app.MapGet("/settlement-runs", async (SettlementRunService service, CancellationToken ct) =>
            Results.Ok((await service.ListRecentAsync(ct)).Select(SettlementHourSummaryResponse.From)))
            .WithName("ListSettlementHours");

        // The sample request from the lesson folder, embedded in the app so the page and the lesson text share one file.
        app.MapGet("/samples/settle-hour.json", () =>
            Results.Stream(
                typeof(SettlementEndpoints).Assembly.GetManifestResourceStream("settle-hour.json")
                    ?? throw new InvalidOperationException("The embedded sample file is missing"),
                "application/json"))
            .WithName("SampleSettleHour");

        app.MapGet("/data-model", (LabDbContext db) => Results.Ok(DataModelDescriber.Describe(db)))
            .WithName("DataModel");

        app.MapGet("/settlement-runs/{settlementHourId:guid}", async (Guid settlementHourId, SettlementRunService service, CancellationToken ct) =>
        {
            var hour = await service.GetAsync(settlementHourId, ct);
            return hour is null
                ? Results.Problem(detail: $"No settlement hour {settlementHourId}", title: "Not found", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(SettlementHourResponse.From(hour));
        }).WithName("GetSettlementHour");

        return app;
    }
}
