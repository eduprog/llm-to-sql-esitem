using LlmToSql.Api.Domain;
using MediatR;

namespace LlmToSql.Api.Features.History;

/// <summary>
/// Classe estática que registra os endpoints Minimal API relacionados ao histórico de consultas.
/// </summary>
public static class HistoryEndpoints
{
    /// <summary>
    /// Mapeia os endpoints do grupo <c>/api/history</c> no roteador da aplicação.
    /// </summary>
    /// <param name="app">Construtor de rotas da aplicação.</param>
    /// <returns>O próprio <paramref name="app"/> para encadeamento de chamadas.</returns>
    public static IEndpointRouteBuilder MapHistoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/history")
            .WithTags("Histórico");

        // GET /api/history?page=1&pageSize=20
        group.MapGet("/", async (
            int page,
            int pageSize,
            ISender sender,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetHistoryQuery(page, pageSize), ct);

            http.Response.Headers.Append("X-Total-Count", result.Total.ToString());
            http.Response.Headers.Append("X-Page", result.Page.ToString());
            http.Response.Headers.Append("X-Page-Size", result.PageSize.ToString());

            return Results.Ok(result.Items);
        })
        .WithName("GetHistory")
        .WithSummary("Lista o histórico de consultas paginado")
        .WithDescription("Retorna os registros de histórico ordenados do mais recente para o mais antigo. Os metadados de paginação (total, página, tamanho) são expostos nos headers X-Total-Count, X-Page e X-Page-Size.")
        .Produces<IReadOnlyList<QueryResponse>>(StatusCodes.Status200OK);

        // GET /api/history/{id}
        group.MapGet("/{id:guid}", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetHistoryByIdQuery(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        })
        .WithName("GetHistoryById")
        .WithSummary("Obtém um registro de histórico pelo ID")
        .WithDescription("Retorna os detalhes completos de um registro de histórico identificado pelo GUID informado.")
        .Produces<QueryResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        // DELETE /api/history/{id}
        group.MapDelete("/{id:guid}", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var deleted = await sender.Send(new DeleteHistoryCommand(id), ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteHistory")
        .WithSummary("Exclui um registro de histórico")
        .WithDescription("Remove permanentemente o registro de histórico identificado pelo GUID informado.")
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status404NotFound);

        return app;
    }
}
