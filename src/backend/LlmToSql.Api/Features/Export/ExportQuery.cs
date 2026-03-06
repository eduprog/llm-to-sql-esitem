using LlmToSql.Api.Domain;
using LlmToSql.Api.Infrastructure.Persistence;
using LlmToSql.Api.Infrastructure.Services;
using MediatR;

namespace LlmToSql.Api.Features.Export;

// ---------------------------------------------------------------------------
// Resultado de exportação
// ---------------------------------------------------------------------------

/// <summary>
/// Resultado de uma exportação bem-sucedida, contendo os bytes do arquivo gerado e os metadados para o download.
/// </summary>
/// <param name="FileContents">Conteúdo binário do arquivo gerado.</param>
/// <param name="ContentType">Tipo MIME do arquivo (ex.: <c>application/pdf</c>).</param>
/// <param name="FileName">Nome sugerido para o arquivo no download.</param>
public record ExportResult(byte[] FileContents, string ContentType, string FileName);

// ---------------------------------------------------------------------------
// Query
// ---------------------------------------------------------------------------

/// <summary>
/// Query MediatR que solicita a exportação de um registro de histórico em um formato específico.
/// </summary>
/// <param name="Id">Identificador único (GUID) do registro de histórico a ser exportado.</param>
/// <param name="Format">Formato de exportação desejado (<see cref="ExportFormat"/>).</param>
public record ExportHistoryQuery(Guid Id, ExportFormat Format) : IRequest<ExportResult?>;

// ---------------------------------------------------------------------------
// Handler
// ---------------------------------------------------------------------------

/// <summary>
/// Handler MediatR que busca o registro de histórico e delega a geração do arquivo ao <see cref="ExportService"/>.
/// Retorna <c>null</c> quando o registro não é encontrado, cabendo ao endpoint retornar 404.
/// </summary>
/// <param name="db">Contexto do Entity Framework Core para busca do registro.</param>
/// <param name="exportService">Serviço responsável pela geração dos arquivos de exportação.</param>
public sealed class ExportHistoryHandler(AppDbContext db, ExportService exportService)
    : IRequestHandler<ExportHistoryQuery, ExportResult?>
{
    /// <summary>
    /// Processa a query gerando o arquivo de exportação no formato solicitado.
    /// </summary>
    /// <param name="request">Query contendo o ID do registro e o formato desejado.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação.</param>
    /// <returns>
    /// <see cref="ExportResult"/> com o arquivo gerado quando encontrado;
    /// <c>null</c> quando o registro não existe.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Lançada quando o formato informado não é suportado.
    /// </exception>
    public async Task<ExportResult?> Handle(ExportHistoryQuery request, CancellationToken cancellationToken)
    {
        var query = await db.QueryHistories.FindAsync([request.Id], cancellationToken);

        if (query is null)
            return null;

        var timestamp = query.CreatedAt.ToString("yyyyMMdd-HHmmss");

        return request.Format switch
        {
            ExportFormat.Pdf => new ExportResult(
                exportService.ExportToPdf(query),
                "application/pdf",
                $"consulta-{timestamp}.pdf"),

            ExportFormat.Html => new ExportResult(
                System.Text.Encoding.UTF8.GetBytes(exportService.ExportToHtml(query)),
                "text/html; charset=utf-8",
                $"consulta-{timestamp}.html"),

            ExportFormat.Markdown => new ExportResult(
                System.Text.Encoding.UTF8.GetBytes(exportService.ExportToMarkdown(query)),
                "text/markdown; charset=utf-8",
                $"consulta-{timestamp}.md"),

            _ => throw new ArgumentOutOfRangeException(nameof(request.Format), "Formato de exportação não suportado.")
        };
    }
}
