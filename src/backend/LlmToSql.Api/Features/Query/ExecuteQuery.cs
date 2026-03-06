using FluentValidation;
using LlmToSql.Api.Domain;
using LlmToSql.Api.Infrastructure.Llm;
using LlmToSql.Api.Infrastructure.Persistence;
using LlmToSql.Api.Infrastructure.Services;
using MediatR;
using System.Diagnostics;
using System.Text.Json;

namespace LlmToSql.Api.Features.Query;

// ---------------------------------------------------------------------------
// Command
// ---------------------------------------------------------------------------

/// <summary>
/// Comando que encapsula uma pergunta em linguagem natural para ser convertida em SQL e executada.
/// </summary>
/// <param name="Question">Pergunta do usuário em linguagem natural (pt-BR ou inglês).</param>
public record ExecuteQueryCommand(string Question) : IRequest<QueryResponse>;

// ---------------------------------------------------------------------------
// Validator
// ---------------------------------------------------------------------------

/// <summary>
/// Validador FluentValidation para o <see cref="ExecuteQueryCommand"/>.
/// Garante que a pergunta não seja vazia nem ultrapasse o tamanho máximo permitido.
/// </summary>
public sealed class ExecuteQueryValidator : AbstractValidator<ExecuteQueryCommand>
{
    /// <summary>Inicializa as regras de validação do comando.</summary>
    public ExecuteQueryValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("A pergunta não pode ser vazia.")
            .MaximumLength(2000).WithMessage("A pergunta não pode ultrapassar 2000 caracteres.");
    }
}

// ---------------------------------------------------------------------------
// Handler
// ---------------------------------------------------------------------------

/// <summary>
/// Handler MediatR responsável por orquestrar o fluxo completo de execução de uma consulta:
/// obtenção do schema, geração de SQL, validação de segurança, execução no banco,
/// formatação da resposta e persistência do histórico.
/// </summary>
/// <param name="llm">Serviço de LLM abstrato — pode ser Anthropic, Ollama ou qualquer implementação futura.</param>
/// <param name="database">Serviço de acesso ao banco de dados PostgreSQL.</param>
/// <param name="validator">Serviço de validação de segurança do SQL gerado.</param>
/// <param name="db">Contexto do Entity Framework Core para persistência do histórico.</param>
/// <param name="logger">Logger para rastreamento do fluxo de execução.</param>
public sealed class ExecuteQueryHandler(
    ILlmService llm,
    DatabaseService database,
    SqlValidatorService validator,
    AppDbContext db,
    ILogger<ExecuteQueryHandler> logger)
    : IRequestHandler<ExecuteQueryCommand, QueryResponse>
{
    /// <summary>
    /// Processa o comando executando o fluxo completo de consulta em linguagem natural.
    /// Em caso de falha em qualquer etapa, persiste o histórico com o erro e relança a exceção.
    /// </summary>
    /// <param name="request">Comando contendo a pergunta do usuário.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação.</param>
    /// <returns><see cref="QueryResponse"/> com o resultado da consulta e a resposta em linguagem natural.</returns>
    /// <exception cref="SqlValidationException">
    /// Lançada quando o SQL gerado pelo Claude não passa na validação de segurança.
    /// </exception>
    public async Task<QueryResponse> Handle(ExecuteQueryCommand request, CancellationToken cancellationToken)
    {
        var history = new QueryHistory { Question = request.Question };
        var sw = Stopwatch.StartNew();

        try
        {
            // 1. Obtém schema do banco (com cache)
            logger.LogInformation("Obtendo schema do banco de dados...");
            var schema = await database.GetSchemaAsync();

            // 2. Gera SQL com o provedor LLM configurado
            logger.LogInformation("Gerando SQL com LLM para: {Question}", request.Question);
            var sql = await llm.GenerateSqlAsync(request.Question, schema, cancellationToken);
            history.GeneratedSql = sql;

            // 3. Valida segurança do SQL
            var validation = validator.Validate(sql);
            if (!validation.IsValid)
            {
                sw.Stop();
                history.Success = false;
                history.ErrorMessage = validation.ErrorMessage;
                history.ExecutionTimeMs = sw.ElapsedMilliseconds;
                db.QueryHistories.Add(history);
                await db.SaveChangesAsync(cancellationToken);

                throw new SqlValidationException(validation.ErrorMessage!, sql);
            }

            // 4. Executa SQL no banco em transação somente-leitura
            logger.LogInformation("Executando SQL no banco de dados...");
            var (results, rowCount) = await database.ExecuteReadOnlyQueryAsync(sql);
            var resultsJson = JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = false });
            history.RawResultsJson = resultsJson;

            // 5. Formata resultado em linguagem natural (pt-BR)
            logger.LogInformation("Formatando resposta com LLM. {RowCount} linha(s) retornada(s).", rowCount);
            var naturalResponse = await llm.FormatResultsAsync(
                request.Question, sql, resultsJson, rowCount, cancellationToken);

            sw.Stop();

            history.NaturalLanguageResponse = naturalResponse;
            history.Success = true;
            history.ExecutionTimeMs = sw.ElapsedMilliseconds;

            db.QueryHistories.Add(history);
            await db.SaveChangesAsync(cancellationToken);

            return new QueryResponse
            {
                Id = history.Id,
                Question = request.Question,
                GeneratedSql = sql,
                NaturalLanguageResponse = naturalResponse,
                Success = true,
                CreatedAt = history.CreatedAt,
                ExecutionTimeMs = history.ExecutionTimeMs
            };
        }
        catch (SqlValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            sw.Stop();
            logger.LogError(ex, "Erro ao processar consulta: {Question}", request.Question);

            history.Success = false;
            history.ErrorMessage = ex.Message;
            history.ExecutionTimeMs = sw.ElapsedMilliseconds;

            db.QueryHistories.Add(history);
            await db.SaveChangesAsync(cancellationToken);

            throw;
        }
    }
}

// ---------------------------------------------------------------------------
// Exceção de domínio
// ---------------------------------------------------------------------------

/// <summary>
/// Exceção lançada quando o SQL gerado pelo Claude não passa na validação de segurança.
/// Carrega tanto a mensagem de erro quanto o SQL problemático para retorno ao cliente.
/// </summary>
/// <param name="message">Mensagem descritiva do problema de validação.</param>
/// <param name="generatedSql">Instrução SQL que falhou na validação.</param>
public sealed class SqlValidationException(string message, string generatedSql)
    : Exception(message)
{
    /// <summary>Instrução SQL que foi rejeitada pela validação de segurança.</summary>
    public string GeneratedSql { get; } = generatedSql;
}
