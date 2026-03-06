using LlmToSql.Api.Infrastructure.Services;
using MediatR;

namespace LlmToSql.Api.Features.Schema;

// ---------------------------------------------------------------------------
// Query
// ---------------------------------------------------------------------------

/// <summary>
/// Query MediatR que solicita a descrição textual do schema do banco de dados PostgreSQL.
/// O resultado pode ser obtido do cache de memória caso já tenha sido carregado anteriormente.
/// </summary>
public record GetSchemaQuery : IRequest<string>;

// ---------------------------------------------------------------------------
// Handler
// ---------------------------------------------------------------------------

/// <summary>
/// Handler MediatR que retorna o schema do banco de dados via <see cref="DatabaseService"/>.
/// </summary>
/// <param name="database">Serviço de acesso ao banco de dados com suporte a cache.</param>
public sealed class GetSchemaHandler(DatabaseService database)
    : IRequestHandler<GetSchemaQuery, string>
{
    /// <summary>
    /// Processa a query retornando a descrição do schema, possivelmente do cache.
    /// </summary>
    /// <param name="request">Query sem parâmetros adicionais.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação.</param>
    /// <returns>String descritiva do schema com tabelas, colunas, PKs e FKs.</returns>
    public async Task<string> Handle(GetSchemaQuery request, CancellationToken cancellationToken) =>
        await database.GetSchemaAsync();
}
