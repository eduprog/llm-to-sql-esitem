using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LlmToSql.Api.Infrastructure.Llm;

/// <summary>
/// Implementação de <see cref="ILlmService"/> que utiliza a API da Anthropic (Claude).
/// Realiza chamadas HTTP para o endpoint <c>https://api.anthropic.com/v1/messages</c>
/// e encapsula os prompts de sistema responsáveis por gerar SQL e formatar resultados.
/// </summary>
/// <param name="httpClient">
/// Cliente HTTP tipado, configurado pelo <c>AddHttpClient&lt;ILlmService, AnthropicLlmService&gt;</c>.
/// </param>
/// <param name="configuration">Configurações da aplicação com chave de API, modelo e limite de tokens.</param>
/// <param name="logger">Logger para rastreamento de chamadas e erros.</param>
public sealed class AnthropicLlmService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<AnthropicLlmService> logger)
    : ILlmService
{
    /// <summary>Chave de API da Anthropic, obrigatória no appsettings (<c>Anthropic:ApiKey</c>).</summary>
    private readonly string _apiKey = configuration["Anthropic:ApiKey"]
        ?? throw new InvalidOperationException("Anthropic:ApiKey não configurado.");

    /// <summary>Identificador do modelo Claude a ser utilizado (ex: <c>claude-opus-4-6</c>).</summary>
    private readonly string _model = configuration["Anthropic:Model"] ?? "claude-opus-4-6";

    /// <summary>Número máximo de tokens a serem gerados em cada resposta.</summary>
    private readonly int _maxTokens = int.Parse(configuration["Anthropic:MaxTokens"] ?? "4096");

    /// <summary>URL base da API de mensagens da Anthropic.</summary>
    private const string AnthropicApiUrl = "https://api.anthropic.com/v1/messages";

    /// <inheritdoc />
    /// <remarks>
    /// Envia ao Claude um prompt de sistema restritivo que instrui o modelo a gerar
    /// apenas instruções SELECT. Remove automaticamente blocos de markdown da resposta.
    /// </remarks>
    public async Task<string> GenerateSqlAsync(
        string question,
        string databaseSchema,
        CancellationToken cancellationToken = default)
    {
        var systemPrompt = $"""
            Você é um especialista em PostgreSQL. Sua função é gerar APENAS consultas SELECT de leitura com base em perguntas em linguagem natural.

            Schema do banco de dados:
            {databaseSchema}

            REGRAS OBRIGATÓRIAS:
            1. Gere APENAS consultas SELECT (ou WITH...SELECT para CTEs)
            2. NUNCA gere INSERT, UPDATE, DELETE, DROP, CREATE, ALTER ou qualquer operação que modifique dados
            3. Use JOINs apropriados, cláusulas WHERE e ORDER BY
            4. Retorne APENAS o SQL, sem explicações, sem markdown, sem blocos de código
            5. Limit de 1000 linhas será aplicado automaticamente
            6. Use aliases descritivos nas colunas quando necessário
            7. Se a pergunta não puder ser respondida com os dados disponíveis, retorne: ERRO: <motivo>
            8. O banco de dados postgreSQL pode conter tabelas com nomes e colunas em português, então preste atenção ao schema fornecido
            9. Case sensitive: use os nomes de tabelas e colunas exatamente como estão no schema
            """;

        var response = await CallAnthropicAsync(systemPrompt, question, cancellationToken);
        var sql = response.Trim();

        if (sql.StartsWith("ERRO:", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(sql);

        // Remove blocos de código markdown caso o modelo insista em usá-los
        sql = Regex.Replace(sql, @"```sql\s*", "", RegexOptions.IgnoreCase);
        sql = Regex.Replace(sql, @"```\s*", "");
        return sql.Trim();
    }

    /// <inheritdoc />
    /// <remarks>
    /// Envia ao Claude um prompt de sistema que instrui o modelo a apresentar
    /// os resultados da query de forma clara e natural em português brasileiro,
    /// usando formatação Markdown.
    /// </remarks>
    public async Task<string> FormatResultsAsync(
        string question,
        string sql,
        string resultsJson,
        long rowCount,
        CancellationToken cancellationToken = default)
    {
        var systemPrompt = """
            Você é um analista de dados especialista em comunicação. Sua função é traduzir resultados de consultas SQL em respostas claras e naturais em português brasileiro.

            REGRAS:
            1. Responda de forma clara, completa e em português brasileiro
            2. Use formatação Markdown para organizar a resposta (listas, tabelas, negrito, etc.)
            3. Destaque os dados mais relevantes
            4. Se houver muitos dados, sumarize os principais pontos
            5. Inclua totais, médias ou outros agregados relevantes quando fizer sentido
            6. Não mencione detalhes técnicos como nomes de tabelas ou SQL
            7. Seja direto e objetivo na resposta
            """;

        var userMessage = $"""
            Pergunta original: {question}

            Consulta executada: {sql}

            Total de registros encontrados: {rowCount}

            Resultados (JSON):
            {resultsJson}

            Por favor, apresente esses dados de forma clara e natural em português.
            """;

        return await CallAnthropicAsync(systemPrompt, userMessage, cancellationToken);
    }

    /// <summary>
    /// Realiza a chamada HTTP à API da Anthropic com os prompts fornecidos.
    /// </summary>
    /// <param name="systemPrompt">Prompt de sistema que define o comportamento do modelo.</param>
    /// <param name="userMessage">Mensagem do usuário a ser processada pelo modelo.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação assíncrona.</param>
    /// <returns>Texto gerado pelo modelo Claude.</returns>
    /// <exception cref="HttpRequestException">
    /// Lançada quando a API retorna um código de status HTTP de erro.
    /// </exception>
    private async Task<string> CallAnthropicAsync(
        string systemPrompt,
        string userMessage,
        CancellationToken cancellationToken)
    {
        var requestBody = new
        {
            model = _model,
            max_tokens = _maxTokens,
            system = systemPrompt,
            messages = new[]
            {
                new { role = "user", content = userMessage }
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        using var request = new HttpRequestMessage(HttpMethod.Post, AnthropicApiUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        request.Headers.Add("x-api-key", _apiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");

        logger.LogDebug("Chamando Anthropic API com modelo {Model}", _model);

        var response = await httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError(
                "Erro na API da Anthropic: {StatusCode} - {Body}",
                response.StatusCode,
                responseBody);
            throw new HttpRequestException(
                $"Erro na API Anthropic: {response.StatusCode} - {responseBody}");
        }

        using var doc = JsonDocument.Parse(responseBody);
        var content = doc.RootElement
            .GetProperty("content")[0]
            .GetProperty("text")
            .GetString();

        return content ?? string.Empty;
    }
}
