namespace LlmToSql.Api.Domain;

/// <summary>
/// Enumera os formatos de exportação suportados para relatórios de consulta.
/// </summary>
public enum ExportFormat
{
    /// <summary>Exportação em PDF usando QuestPDF.</summary>
    Pdf,

    /// <summary>Exportação em HTML com estilos embutidos.</summary>
    Html,

    /// <summary>Exportação em Markdown puro.</summary>
    Markdown
}
