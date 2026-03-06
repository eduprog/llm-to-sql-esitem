using LlmToSql.Api.Infrastructure.Persistence;
using MediatR;

namespace LlmToSql.Api.Features.History;

// ---------------------------------------------------------------------------
// Command
// ---------------------------------------------------------------------------

/// <summary>
/// Comando MediatR que solicita a exclusão permanente de um registro de histórico.
/// </summary>
/// <param name="Id">Identificador único (GUID) do registro a ser excluído.</param>
public record DeleteHistoryCommand(Guid Id) : IRequest<bool>;

// ---------------------------------------------------------------------------
// Handler
// ---------------------------------------------------------------------------

/// <summary>
/// Handler MediatR que remove permanentemente um registro de histórico do banco de dados.
/// Retorna <c>false</c> quando o registro não é encontrado, permitindo que o endpoint retorne 404.
/// </summary>
/// <param name="db">Contexto do Entity Framework Core para acesso ao banco de dados.</param>
public sealed class DeleteHistoryHandler(AppDbContext db)
    : IRequestHandler<DeleteHistoryCommand, bool>
{
    /// <summary>
    /// Processa o comando de exclusão buscando o registro pelo ID e removendo-o do banco.
    /// </summary>
    /// <param name="request">Comando com o ID do registro a ser excluído.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação.</param>
    /// <returns>
    /// <c>true</c> quando o registro foi encontrado e excluído com sucesso;
    /// <c>false</c> quando o registro não existe.
    /// </returns>
    public async Task<bool> Handle(DeleteHistoryCommand request, CancellationToken cancellationToken)
    {
        var query = await db.QueryHistories.FindAsync([request.Id], cancellationToken);

        if (query is null)
            return false;

        db.QueryHistories.Remove(query);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
