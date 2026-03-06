using LlmToSql.Api.Domain;
using LlmToSql.Api.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LlmToSql.Api.Features.History;

// ---------------------------------------------------------------------------
// Query paginada
// ---------------------------------------------------------------------------

/// <summary>
/// Query MediatR que solicita a listagem paginada do histórico de consultas.
/// </summary>
/// <param name="Page">Número da página (mínimo 1).</param>
/// <param name="PageSize">Quantidade de itens por página (entre 1 e 100).</param>
public record GetHistoryQuery(int Page = 1, int PageSize = 20) : IRequest<PagedResult<QueryResponse>>;

// ---------------------------------------------------------------------------
// Resultado paginado
// ---------------------------------------------------------------------------

/// <summary>
/// Resultado paginado genérico retornado por queries de listagem.
/// </summary>
/// <typeparam name="T">Tipo dos itens da lista.</typeparam>
/// <param name="Items">Itens da página atual.</param>
/// <param name="Total">Total de registros existentes no banco.</param>
/// <param name="Page">Número da página atual.</param>
/// <param name="PageSize">Tamanho da página.</param>
public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

// ---------------------------------------------------------------------------
// Handler
// ---------------------------------------------------------------------------

/// <summary>
/// Handler MediatR que retorna o histórico de consultas ordenado por data decrescente, com suporte a paginação.
/// </summary>
/// <param name="db">Contexto do Entity Framework Core para consulta ao banco de dados.</param>
public sealed class GetHistoryHandler(AppDbContext db)
    : IRequestHandler<GetHistoryQuery, PagedResult<QueryResponse>>
{
    /// <summary>
    /// Processa a query retornando a página solicitada do histórico de consultas.
    /// </summary>
    /// <param name="request">Query com os parâmetros de paginação.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação.</param>
    /// <returns><see cref="PagedResult{QueryResponse}"/> com os itens da página e metadados de paginação.</returns>
    public async Task<PagedResult<QueryResponse>> Handle(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var page = Math.Max(1, request.Page);

        var total = await db.QueryHistories.CountAsync(cancellationToken);

        var items = await db.QueryHistories
            .OrderByDescending(q => q.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(q => new QueryResponse
            {
                Id = q.Id,
                Question = q.Question,
                GeneratedSql = q.GeneratedSql,
                NaturalLanguageResponse = q.NaturalLanguageResponse,
                Success = q.Success,
                ErrorMessage = q.ErrorMessage,
                CreatedAt = q.CreatedAt,
                ExecutionTimeMs = q.ExecutionTimeMs
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<QueryResponse>(items, total, page, pageSize);
    }
}
