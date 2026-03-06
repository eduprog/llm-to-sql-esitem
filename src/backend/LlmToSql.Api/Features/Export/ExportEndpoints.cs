using LlmToSql.Api.Domain;
using MediatR;

namespace LlmToSql.Api.Features.Export;

/// <summary>
/// Classe estática que registra os endpoints Minimal API relacionados à exportação de relatórios de consulta.
/// </summary>
public static class ExportEndpoints
{
    /// <summary>
    /// Mapeia os endpoints do grupo <c>/api/export</c> no roteador da aplicação.
    /// </summary>
    /// <param name="app">Construtor de rotas da aplicação.</param>
    /// <returns>O próprio <paramref name="app"/> para encadeamento de chamadas.</returns>
    public static IEndpointRouteBuilder MapExportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/export")
            .WithTags("Exportação");

        // GET /api/export/{id}/pdf
        group.MapGet("/{id:guid}/pdf", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new ExportHistoryQuery(id, ExportFormat.Pdf), ct);
            return result is null
                ? Results.NotFound()
                : Results.File(result.FileContents, result.ContentType, result.FileName);
        })
        .WithName("ExportPdf")
        .WithSummary("Exporta um relatório de consulta em PDF")
        .WithDescription("Gera e faz o download de um relatório PDF formatado com a pergunta, resposta e SQL gerado.")
        .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
        .Produces(StatusCodes.Status404NotFound);

        // GET /api/export/{id}/html
        group.MapGet("/{id:guid}/html", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new ExportHistoryQuery(id, ExportFormat.Html), ct);
            return result is null
                ? Results.NotFound()
                : Results.File(result.FileContents, result.ContentType, result.FileName);
        })
        .WithName("ExportHtml")
        .WithSummary("Exporta um relatório de consulta em HTML")
        .WithDescription("Gera e faz o download de um relatório HTML estilizado com a pergunta, resposta e SQL gerado.")
        .Produces(StatusCodes.Status200OK, contentType: "text/html")
        .Produces(StatusCodes.Status404NotFound);

        // GET /api/export/{id}/markdown
        group.MapGet("/{id:guid}/markdown", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new ExportHistoryQuery(id, ExportFormat.Markdown), ct);
            return result is null
                ? Results.NotFound()
                : Results.File(result.FileContents, result.ContentType, result.FileName);
        })
        .WithName("ExportMarkdown")
        .WithSummary("Exporta um relatório de consulta em Markdown")
        .WithDescription("Gera e faz o download de um relatório em formato Markdown com a pergunta, resposta e SQL gerado.")
        .Produces(StatusCodes.Status200OK, contentType: "text/markdown")
        .Produces(StatusCodes.Status404NotFound);

        return app;
    }
}
