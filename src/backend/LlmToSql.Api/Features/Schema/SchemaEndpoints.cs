using MediatR;

namespace LlmToSql.Api.Features.Schema;

/// <summary>
/// Classe estática que registra os endpoints Minimal API relacionados ao schema do banco de dados.
/// </summary>
public static class SchemaEndpoints
{
    /// <summary>
    /// Mapeia os endpoints do grupo <c>/api/schema</c> no roteador da aplicação.
    /// </summary>
    /// <param name="app">Construtor de rotas da aplicação.</param>
    /// <returns>O próprio <paramref name="app"/> para encadeamento de chamadas.</returns>
    public static IEndpointRouteBuilder MapSchemaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/schema")
            .WithTags("Schema");

        // GET /api/schema
        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
        {
            var schema = await sender.Send(new GetSchemaQuery(), ct);
            return Results.Ok(new { schema });
        })
        .WithName("GetSchema")
        .WithSummary("Retorna a descrição do schema do banco de dados")
        .WithDescription("Obtém a representação textual do schema PostgreSQL público, incluindo tabelas, colunas, tipos, chaves primárias e estrangeiras. O resultado é mantido em cache por 10 minutos.")
        .Produces(StatusCodes.Status200OK);

        // POST /api/schema/refresh
        group.MapPost("/refresh", async (ISender sender, CancellationToken ct) =>
        {
            var message = await sender.Send(new RefreshSchemaCacheCommand(), ct);
            return Results.Ok(new { mensagem = message });
        })
        .WithName("RefreshSchemaCache")
        .WithSummary("Invalida o cache do schema do banco de dados")
        .WithDescription("Remove o schema armazenado em cache, forçando uma nova leitura do information_schema na próxima chamada ao endpoint GET /api/schema ou ao executar uma consulta.")
        .Produces(StatusCodes.Status200OK);

        return app;
    }
}
