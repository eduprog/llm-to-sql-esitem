using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LlmToSql.Api.Infrastructure.Llm;

/// <summary>
/// Implementação de <see cref="ILlmService"/> que utiliza um modelo local via Ollama.
/// Realiza chamadas HTTP para o endpoint <c>POST /api/chat</c> do servidor Ollama
/// e encapsula os prompts de sistema responsáveis por gerar SQL e formatar resultados.
/// </summary>
/// <remarks>
/// Requer um servidor Ollama em execução, configurado em <c>Ollama:BaseUrl</c> no appsettings.
/// O modelo a ser utilizado deve estar previamente baixado via <c>ollama pull &lt;model&gt;</c>.
/// </remarks>
/// <param name="httpClient">
/// Cliente HTTP tipado, configurado pelo <c>AddHttpClient&lt;ILlmService, OllamaLlmService&gt;</c>.
/// </param>
/// <param name="configuration">Configurações da aplicação com URL base e nome do modelo.</param>
/// <param name="logger">Logger para rastreamento de chamadas e erros.</param>
public sealed class OllamaLlmService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<OllamaLlmService> logger)
    : ILlmService
{
    /// <summary>URL base do servidor Ollama (ex: <c>http://localhost:11434</c>).</summary>
    private readonly string _baseUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";

    /// <summary>Nome do modelo Ollama a ser utilizado (ex: <c>llama3.2</c>).</summary>
    private readonly string _model = configuration["Ollama:Model"] ?? "llama3.2";

    /// <inheritdoc />
    /// <remarks>
    /// Envia ao modelo Ollama um prompt de sistema restritivo que instrui o modelo a gerar
    /// apenas instruções SELECT. Remove automaticamente blocos de markdown da resposta.
    /// </remarks>
    public async Task<string> GenerateSqlAsync(
        string question,
        string databaseSchema,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Gerando SQL para pergunta: {Question}", question);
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
        logger.LogDebug("Enviando prompt para Ollama: {Prompt}", systemPrompt);
        var response = await CallOllamaAsync(systemPrompt, question, cancellationToken);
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
    /// Envia ao modelo Ollama um prompt de sistema que instrui o modelo a apresentar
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

        return await CallOllamaAsync(systemPrompt, userMessage, cancellationToken);
    }

    /// <summary>
    /// Realiza a chamada HTTP à API do Ollama no endpoint <c>/api/chat</c>.
    /// </summary>
    /// <param name="systemPrompt">Prompt de sistema enviado na mensagem de role <c>system</c>.</param>
    /// <param name="userMessage">Mensagem do usuário enviada na mensagem de role <c>user</c>.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação assíncrona.</param>
    /// <returns>Texto gerado pelo modelo local Ollama.</returns>
    /// <exception cref="HttpRequestException">
    /// Lançada quando a API retorna um código de status HTTP de erro.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando a resposta do Ollama não contém o campo esperado <c>message.content</c>.
    /// </exception>
    private async Task<string> CallOllamaAsync(
        string systemPrompt,
        string userMessage,
        CancellationToken cancellationToken)
    {
        var chatUrl = $"{_baseUrl.TrimEnd('/')}/api/chat";

        var requestBody = new
        {
            model = _model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user",   content = userMessage  }
            },
            stream = false
        };

        var json = JsonSerializer.Serialize(requestBody);
        using var request = new HttpRequestMessage(HttpMethod.Post, chatUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        logger.LogDebug("Chamando Ollama API em {Url} com modelo {Model}", chatUrl, _model);

        var response = await httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError(
                "Erro na API do Ollama: {StatusCode} - {Body}",
                response.StatusCode,
                responseBody);
            throw new HttpRequestException(
                $"Erro na API Ollama: {response.StatusCode} - {responseBody}");
        }

        using var doc = JsonDocument.Parse(responseBody);

        // Estrutura de resposta do Ollama: { "message": { "role": "assistant", "content": "..." } }
        if (!doc.RootElement.TryGetProperty("message", out var messageElement) ||
            !messageElement.TryGetProperty("content", out var contentElement))
        {
            logger.LogError("Resposta inesperada do Ollama: {Body}", responseBody);
            throw new InvalidOperationException(
                "Resposta do Ollama não contém o campo 'message.content' esperado.");
        }

        return contentElement.GetString() ?? string.Empty;
    }
}
