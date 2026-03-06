namespace LlmToSql.Api.Infrastructure.Llm;

/// <summary>
/// Contrato para provedores de LLM (Large Language Model).
/// Define as operações de alto nível utilizadas pelo domínio da aplicação,
/// permitindo trocar a implementação subjacente (Anthropic, Ollama, etc.)
/// sem alterar handlers MediatR ou demais serviços consumidores.
/// </summary>
public interface ILlmService
{
    /// <summary>
    /// Gera uma query SQL SELECT a partir de uma pergunta em linguagem natural e do schema do banco de dados.
    /// </summary>
    /// <param name="question">Pergunta do usuário em linguagem natural (pt-BR ou inglês).</param>
    /// <param name="databaseSchema">Descrição textual do schema do banco de dados PostgreSQL.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação assíncrona.</param>
    /// <returns>
    /// Instrução SQL SELECT gerada pelo modelo, sem blocos de markdown.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o modelo indica que a pergunta não pode ser respondida com os dados disponíveis.
    /// </exception>
    Task<string> GenerateSqlAsync(
        string question,
        string databaseSchema,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Formata os resultados de uma query SQL em linguagem natural clara e objetiva em pt-BR.
    /// </summary>
    /// <param name="question">Pergunta original do usuário.</param>
    /// <param name="sql">Instrução SQL executada para obter os resultados.</param>
    /// <param name="resultsJson">Resultado bruto da query serializado em JSON.</param>
    /// <param name="rowCount">Número total de linhas retornadas pela query.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação assíncrona.</param>
    /// <returns>
    /// Texto em Markdown descrevendo os resultados de forma natural em português brasileiro.
    /// </returns>
    Task<string> FormatResultsAsync(
        string question,
        string sql,
        string resultsJson,
        long rowCount,
        CancellationToken cancellationToken = default);
}
