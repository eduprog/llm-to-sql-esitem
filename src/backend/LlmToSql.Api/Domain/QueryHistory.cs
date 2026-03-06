using System.ComponentModel.DataAnnotations;

namespace LlmToSql.Api.Domain;

/// <summary>
/// Entidade de domínio que representa o histórico de uma consulta executada pelo usuário.
/// Persiste tanto o SQL gerado quanto a resposta em linguagem natural produzida pelo Claude.
/// </summary>
public class QueryHistory
{
    /// <summary>Identificador único do registro de histórico.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Pergunta original feita pelo usuário em linguagem natural.</summary>
    [Required]
    public string Question { get; set; } = string.Empty;

    /// <summary>SQL SELECT gerado pelo Claude com base na pergunta e no schema do banco.</summary>
    public string GeneratedSql { get; set; } = string.Empty;

    /// <summary>Resposta formatada em linguagem natural (pt-BR) gerada pelo Claude após executar o SQL.</summary>
    public string NaturalLanguageResponse { get; set; } = string.Empty;

    /// <summary>Resultado bruto da query serializado em JSON, armazenado para eventual re-exportação.</summary>
    public string? RawResultsJson { get; set; }

    /// <summary>Indica se a consulta foi executada com sucesso.</summary>
    public bool Success { get; set; }

    /// <summary>Mensagem de erro quando <see cref="Success"/> é <c>false</c>.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Data e hora UTC em que o registro foi criado.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Tempo total de execução do fluxo completo em milissegundos.</summary>
    public long ExecutionTimeMs { get; set; }
}
