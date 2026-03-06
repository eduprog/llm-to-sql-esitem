using FluentValidation;
using LlmToSql.Api.Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LlmToSql.Api.Features.Query;

/// <summary>
/// Classe estática que registra os endpoints Minimal API relacionados à execução de consultas em linguagem natural.
/// </summary>
public static class ExecuteQueryEndpoint
{
    /// <summary>
    /// Mapeia os endpoints do grupo <c>/api/query</c> no roteador da aplicação.
    /// </summary>
    /// <param name="app">Construtor de rotas da aplicação.</param>
    /// <returns>O próprio <paramref name="app"/> para encadeamento de chamadas.</returns>
    public static IEndpointRouteBuilder MapQueryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/query")
            .WithTags("Consultas");

        // POST /api/query
        group.MapPost("/", async (
            [FromBody] ExecuteQueryCommand command,
            ISender sender,
            CancellationToken ct) =>
        {
            try
            {
                var result = await sender.Send(command, ct);
                return Results.Ok(result);
            }
            catch (ValidationException ex)
            {
                var errors = ex.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray());

                return Results.UnprocessableEntity(new { erros = errors });
            }
            catch (SqlValidationException ex)
            {
                return Results.UnprocessableEntity(new
                {
                    erro = ex.Message,
                    sqlGerado = ex.GeneratedSql
                });
            }
            catch (Exception ex)
            {
                // Inclui o tipo da exceção no detail para facilitar o diagnóstico.
                // Ex: "[NpgsqlException] Exception while reading from stream" indica problema de DB.
                //     "[TaskCanceledException] ..." indica timeout do HttpClient da LLM.
                //     "[HttpRequestException] ..." indica falha na chamada à LLM.
                var detail = $"[{ex.GetType().Name}] {ex.Message}";
                if (ex.InnerException is not null)
                    detail += $" → [{ex.InnerException.GetType().Name}] {ex.InnerException.Message}";

                return Results.Problem(
                    detail: detail,
                    statusCode: 500,
                    title: "Erro interno ao processar a consulta.");
            }
        })
        .WithName("ExecuteQuery")
        .WithSummary("Executa uma consulta em linguagem natural")
        .WithDescription("""
            Recebe uma pergunta em linguagem natural, gera o SQL correspondente via Claude (Anthropic),
            valida que é somente leitura, executa no PostgreSQL e retorna a resposta formatada em pt-BR.
            O resultado é persistido automaticamente no histórico.
            """)
        .Produces<QueryResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status422UnprocessableEntity)
        .Produces(StatusCodes.Status500InternalServerError);

        return app;
    }
}
