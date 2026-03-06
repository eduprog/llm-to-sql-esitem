using LlmToSql.Api.Domain;
using Markdig;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text.RegularExpressions;

namespace LlmToSql.Api.Infrastructure.Services;

/// <summary>
/// Serviço responsável pela geração de relatórios de consulta nos formatos PDF, HTML e Markdown.
/// Utiliza QuestPDF para geração de PDFs e Markdig para conversão de Markdown em HTML.
/// </summary>
public class ExportService
{
    /// <summary>
    /// Gera um documento PDF formatado a partir de um registro de histórico de consulta.
    /// </summary>
    /// <param name="query">Registro de histórico contendo a pergunta, SQL e resposta em linguagem natural.</param>
    /// <returns>Array de bytes representando o PDF gerado.</returns>
    public byte[] ExportToPdf(QueryHistory query)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

                page.Header().Column(col =>
                {
                    col.Item()
                        .Text("LLM to SQL — Relatório de Consulta")
                        .Bold()
                        .FontSize(18)
                        .FontColor(Colors.Blue.Darken2);

                    col.Item().PaddingTop(4)
                        .Text($"Gerado em: {query.CreatedAt.ToLocalTime():dd/MM/yyyy HH:mm:ss}")
                        .FontSize(9)
                        .FontColor(Colors.Grey.Darken1);

                    col.Item().PaddingTop(2).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                });

                page.Content().PaddingTop(16).Column(col =>
                {
                    col.Item().Text("Pergunta").Bold().FontSize(13).FontColor(Colors.Grey.Darken3);
                    col.Item().PaddingTop(4).Background(Colors.Blue.Lighten5)
                        .Padding(8).Text(query.Question).FontSize(12);

                    col.Item().PaddingTop(16).Text("Resposta").Bold().FontSize(13).FontColor(Colors.Grey.Darken3);
                    col.Item().PaddingTop(4).Text(StripMarkdown(query.NaturalLanguageResponse)).FontSize(11);

                    col.Item().PaddingTop(20).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                    col.Item().PaddingTop(12).Text("SQL Gerado").Bold().FontSize(11).FontColor(Colors.Grey.Darken2);
                    col.Item().PaddingTop(4)
                        .Background(Colors.Grey.Lighten4)
                        .Padding(8)
                        .Text(query.GeneratedSql)
                        .FontFamily("Courier New")
                        .FontSize(9)
                        .FontColor(Colors.Grey.Darken3);

                    col.Item().PaddingTop(8)
                        .Text($"Tempo de execução: {query.ExecutionTimeMs}ms")
                        .FontSize(9)
                        .FontColor(Colors.Grey.Medium);
                });

                page.Footer().AlignCenter()
                    .Text(text =>
                    {
                        text.Span("Página ").FontSize(9).FontColor(Colors.Grey.Medium);
                        text.CurrentPageNumber().FontSize(9).FontColor(Colors.Grey.Medium);
                        text.Span(" de ").FontSize(9).FontColor(Colors.Grey.Medium);
                        text.TotalPages().FontSize(9).FontColor(Colors.Grey.Medium);
                    });
            });
        });

        return document.GeneratePdf();
    }

    /// <summary>
    /// Gera um documento HTML completo e estilizado a partir de um registro de histórico de consulta.
    /// A resposta em Markdown é convertida para HTML usando Markdig.
    /// </summary>
    /// <param name="query">Registro de histórico contendo a pergunta, SQL e resposta em linguagem natural.</param>
    /// <returns>String com o HTML completo e estilos embutidos.</returns>
    public string ExportToHtml(QueryHistory query)
    {
        var responseHtml = Markdown.ToHtml(query.NaturalLanguageResponse);
        var timestamp = query.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss");

        return $$"""
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head>
                <meta charset="UTF-8">
                <meta name="viewport" content="width=device-width, initial-scale=1.0">
                <title>Relatório — {{EscapeHtml(query.Question)}}</title>
                <style>
                    * { box-sizing: border-box; margin: 0; padding: 0; }
                    body { font-family: 'Segoe UI', system-ui, sans-serif; background: #f8fafc; color: #1e293b; line-height: 1.6; }
                    .container { max-width: 860px; margin: 40px auto; background: #fff; border-radius: 12px; box-shadow: 0 2px 16px rgba(0,0,0,.08); overflow: hidden; }
                    .header { background: linear-gradient(135deg, #1e40af 0%, #3b82f6 100%); color: #fff; padding: 32px 40px; }
                    .header h1 { font-size: 1.5rem; font-weight: 700; margin-bottom: 4px; }
                    .header small { opacity: .8; font-size: .85rem; }
                    .content { padding: 40px; }
                    .section { margin-bottom: 28px; }
                    .section-label { font-size: .75rem; font-weight: 700; text-transform: uppercase; letter-spacing: .08em; color: #64748b; margin-bottom: 8px; }
                    .question-box { background: #eff6ff; border-left: 4px solid #3b82f6; padding: 16px 20px; border-radius: 0 8px 8px 0; font-size: 1.05rem; color: #1e3a8a; }
                    .response { line-height: 1.8; }
                    .response h1,.response h2,.response h3 { margin: 16px 0 8px; color: #1e293b; }
                    .response p { margin-bottom: 12px; }
                    .response ul,.response ol { margin: 8px 0 12px 24px; }
                    .response table { width: 100%; border-collapse: collapse; margin: 12px 0; }
                    .response th { background: #f1f5f9; padding: 8px 12px; text-align: left; font-weight: 600; border: 1px solid #e2e8f0; }
                    .response td { padding: 8px 12px; border: 1px solid #e2e8f0; }
                    .response tr:nth-child(even) td { background: #f8fafc; }
                    .sql-section { background: #0f172a; border-radius: 8px; overflow: hidden; }
                    .sql-header { background: #1e293b; padding: 8px 16px; display: flex; justify-content: space-between; align-items: center; }
                    .sql-header span { color: #94a3b8; font-size: .8rem; font-family: monospace; }
                    .sql-code { padding: 16px; color: #e2e8f0; font-family: 'Courier New', monospace; font-size: .85rem; white-space: pre-wrap; word-break: break-all; }
                    .meta { margin-top: 24px; padding-top: 16px; border-top: 1px solid #e2e8f0; font-size: .8rem; color: #94a3b8; }
                </style>
            </head>
            <body>
                <div class="container">
                    <div class="header">
                        <h1>Relatório de Consulta</h1>
                        <small>Gerado em {{timestamp}}</small>
                    </div>
                    <div class="content">
                        <div class="section">
                            <div class="section-label">Pergunta</div>
                            <div class="question-box">{{EscapeHtml(query.Question)}}</div>
                        </div>
                        <div class="section">
                            <div class="section-label">Resposta</div>
                            <div class="response">{{responseHtml}}</div>
                        </div>
                        <div class="section">
                            <div class="section-label">SQL Gerado</div>
                            <div class="sql-section">
                                <div class="sql-header">
                                    <span>PostgreSQL</span>
                                    <span>{{query.ExecutionTimeMs}}ms</span>
                                </div>
                                <div class="sql-code">{{EscapeHtml(query.GeneratedSql)}}</div>
                            </div>
                        </div>
                        <div class="meta">ID: {{query.Id}} &bull; {{timestamp}} &bull; {{query.ExecutionTimeMs}}ms</div>
                    </div>
                </div>
            </body>
            </html>
            """;
    }

    /// <summary>
    /// Gera um documento Markdown a partir de um registro de histórico de consulta.
    /// </summary>
    /// <param name="query">Registro de histórico contendo a pergunta, SQL e resposta em linguagem natural.</param>
    /// <returns>String com o conteúdo completo em formato Markdown.</returns>
    public string ExportToMarkdown(QueryHistory query)
    {
        var timestamp = query.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss");

        return $"""
            # Relatório de Consulta

            **Gerado em:** {timestamp}

            ---

            ## Pergunta

            > {query.Question}

            ## Resposta

            {query.NaturalLanguageResponse}

            ---

            ## SQL Gerado

            ```sql
            {query.GeneratedSql}
            ```

            ---

            *ID: {query.Id} | Tempo de execução: {query.ExecutionTimeMs}ms*
            """;
    }

    /// <summary>
    /// Escapa caracteres especiais HTML em um texto para evitar injeção de código.
    /// </summary>
    /// <param name="text">Texto a ser escapado.</param>
    /// <returns>Texto com os caracteres especiais HTML substituídos por entidades.</returns>
    private static string EscapeHtml(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>
    /// Remove marcadores básicos de Markdown de um texto para produzir texto simples, utilizado no PDF.
    /// </summary>
    /// <param name="markdown">Texto com formatação Markdown.</param>
    /// <returns>Texto sem marcadores de formatação Markdown.</returns>
    private static string StripMarkdown(string markdown)
    {
        var text = Regex.Replace(markdown, @"\*\*(.+?)\*\*", "$1");
        text = Regex.Replace(text, @"\*(.+?)\*", "$1");
        text = Regex.Replace(text, @"#{1,6}\s+", "");
        text = Regex.Replace(text, @"`{1,3}[^`]*`{1,3}", "");
        text = Regex.Replace(text, @"\[(.+?)\]\(.+?\)", "$1");
        return text;
    }
}
