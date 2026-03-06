using LlmToSql.Api.Domain;
using LlmToSql.Api.Infrastructure.Persistence;
using MediatR;

namespace LlmToSql.Api.Features.History;

// ---------------------------------------------------------------------------
// Query por ID
// ---------------------------------------------------------------------------

/// <summary>
/// Query MediatR que solicita um único registro de histórico pelo seu identificador único.
/// </summary>
/// <param name="Id">Identificador único (GUID) do registro de histórico.</param>
public record GetHistoryByIdQuery(Guid Id) : IRequest<QueryResponse?>;

// ---------------------------------------------------------------------------
// Handler
// ---------------------------------------------------------------------------

/// <summary>
/// Handler MediatR que busca um registro de histórico pelo ID e o retorna como <see cref="QueryResponse"/>.
/// Retorna <c>null</c> quando o registro não existe, cabendo ao endpoint produzir o 404.
/// </summary>
/// <param name="db">Contexto do Entity Framework Core para consulta ao banco de dados.</param>
public sealed class GetHistoryByIdHandler(AppDbContext db)
    : IRequestHandler<GetHistoryByIdQuery, QueryResponse?>
{
    /// <summary>
    /// Processa a query buscando o registro pelo ID informado.
    /// </summary>
    /// <param name="request">Query contendo o ID do registro desejado.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação.</param>
    /// <returns>
    /// <see cref="QueryResponse"/> quando encontrado; <c>null</c> caso contrário.
    /// </returns>
    public async Task<QueryResponse?> Handle(GetHistoryByIdQuery request, CancellationToken cancellationToken)
    {
        var query = await db.QueryHistories.FindAsync([request.Id], cancellationToken);

        if (query is null)
            return null;

        return new QueryResponse
        {
            Id = query.Id,
            Question = query.Question,
            GeneratedSql = query.GeneratedSql,
            NaturalLanguageResponse = query.NaturalLanguageResponse,
            Success = query.Success,
            ErrorMessage = query.ErrorMessage,
            CreatedAt = query.CreatedAt,
            ExecutionTimeMs = query.ExecutionTimeMs
        };
    }
}
