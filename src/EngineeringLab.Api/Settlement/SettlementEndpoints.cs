using EngineeringLab.Application.Settlement;
using EngineeringLab.Domain.Settlement;
using EngineeringLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EngineeringLab.Api.Settlement;

public static class SettlementEndpoints
{
    public static IEndpointRouteBuilder MapSettlementEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost("/settlement-statements", async (SettlePeriodRequest request, SettlementStatementService service, CancellationToken ct) =>
        {
            try
            {
                var period = await service.SettlePeriodAsync(
                    new SettlePeriodCommand(
                        request.AccountId,
                        request.NodeId,
                        request.PeriodStart,
                        request.PeriodEnd,
                        request.Trades,
                        request.DaPrice,
                        request.RtPrice,
                        request.MeterIntervals,
                        request.RtIntervalPrices,
                        request.SourceFileId),
                    ct);
                return Results.Created($"/settlement-statements/{period.Id}", DeliveryPeriodResponse.From(period));
            }
            catch (InvalidSettlementInputException ex)
            {
                return Results.Problem(detail: ex.Message, title: "The inputs cannot be settled", statusCode: StatusCodes.Status422UnprocessableEntity);
            }
            catch (PeriodAlreadySettledException ex)
            {
                return Results.Problem(detail: ex.Message, title: "Already settled", statusCode: StatusCodes.Status409Conflict);
            }
        }).WithName("SettlePeriod");

        // Starting the lesson again. Switched on only on a developer machine (appsettings.Development.json).
        app.MapPost("/lesson/reset", async (IConfiguration configuration, SettlementStatementService service, LabDbContext db, CancellationToken ct) =>
        {
            if (!configuration.GetValue("Lesson:AllowReset", false))
            {
                return Results.Problem(
                    detail: "Starting again is only allowed on a developer machine.",
                    title: "Not allowed",
                    statusCode: StatusCodes.Status403Forbidden);
            }

            await service.ResetAllAsync(ct);
            // The meter data provider is a separate system: starting again only forgets what it has sent.
            await db.MeterFiles.ExecuteUpdateAsync(s => s.SetProperty(f => f.TimesSent, 0).SetProperty(f => f.LastSentAt, (DateTimeOffset?)null), ct);
            return Results.NoContent();
        }).WithName("ResetLesson");

        app.MapGet("/settlement-statements", async (SettlementStatementService service, CancellationToken ct) =>
            Results.Ok((await service.ListRecentAsync(ct)).Select(DeliveryPeriodSummaryResponse.From)))
            .WithName("ListDeliveryPeriods");

        app.MapPost("/settlement-statements/{deliveryPeriodId:guid}/revisions", async (Guid deliveryPeriodId, ReviseStatementRequest request, SettlementStatementService service, CancellationToken ct) =>
        {
            try
            {
                var result = await service.ReviseStatementAsync(deliveryPeriodId, request.SourceFileId, request.MeterIntervals, ct);
                var body = SettlementStatementResponse.From(result.Statement);
                return result.Created ? Results.Created($"/settlement-statements/{deliveryPeriodId}", body) : Results.Ok(body);
            }
            catch (DeliveryPeriodNotFoundException ex)
            {
                return Results.Problem(detail: ex.Message, title: "Not found", statusCode: StatusCodes.Status404NotFound);
            }
            catch (InvalidSettlementInputException ex)
            {
                return Results.Problem(detail: ex.Message, title: "The inputs cannot be settled", statusCode: StatusCodes.Status422UnprocessableEntity);
            }
            catch (SourceFileConflictException ex)
            {
                return Results.Problem(detail: ex.Message, title: "Source file conflict", statusCode: StatusCodes.Status409Conflict);
            }
        }).WithName("ReviseStatement");

        // The sample request from the lesson folder, embedded in the app so the page and the lesson text share one file.
        app.MapGet("/samples/{name}", (string name) =>
            name is "settle-hour.json" or "corrected-meter-file.json"
                ? Results.Stream(
                    typeof(SettlementEndpoints).Assembly.GetManifestResourceStream(name)
                        ?? throw new InvalidOperationException($"The embedded sample file {name} is missing"),
                    "application/json")
                : Results.NotFound())
            .WithName("Sample");

        app.MapGet("/data-model", (LabDbContext db) => Results.Ok(DataModelDescriber.Describe(db)))
            .WithName("DataModel");

        app.MapGet("/settlement-statements/{deliveryPeriodId:guid}", async (Guid deliveryPeriodId, SettlementStatementService service, CancellationToken ct) =>
        {
            var period = await service.GetAsync(deliveryPeriodId, ct);
            return period is null
                ? Results.Problem(detail: $"No delivery period {deliveryPeriodId}", title: "Not found", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(DeliveryPeriodResponse.From(period));
        }).WithName("GetDeliveryPeriod");

        return app;
    }
}
