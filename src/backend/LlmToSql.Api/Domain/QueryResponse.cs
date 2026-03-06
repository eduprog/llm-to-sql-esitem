namespace LlmToSql.Api.Domain;

/// <summary>
/// DTO de resposta compartilhado retornado pelos endpoints de consulta e histórico.
/// Representa o resultado completo de uma consulta em linguagem natural convertida para SQL.
/// </summary>
public class QueryResponse
{
    /// <summary>Identificador único do registro de histórico associado.</summary>
    public Guid Id { get; set; }

    /// <summary>Pergunta original feita pelo usuário em linguagem natural.</summary>
    public string Question { get; set; } = string.Empty;

    /// <summary>SQL SELECT gerado pelo Claude com base na pergunta e no schema do banco.</summary>
    public string GeneratedSql { get; set; } = string.Empty;

    /// <summary>Resposta formatada em linguagem natural (pt-BR) produzida pelo Claude.</summary>
    public string NaturalLanguageResponse { get; set; } = string.Empty;

    /// <summary>Indica se o fluxo completo de consulta foi concluído com êxito.</summary>
    public bool Success { get; set; }

    /// <summary>Mensagem de erro descritiva quando <see cref="Success"/> é <c>false</c>.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Data e hora UTC em que a consulta foi registrada.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Tempo total de execução do fluxo completo em milissegundos.</summary>
    public long ExecutionTimeMs { get; set; }
}
