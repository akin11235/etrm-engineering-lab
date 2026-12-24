using EngineeringLab.Application.Settlement;
using EngineeringLab.Domain.Settlement;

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
