using LlmToSql.Api.Infrastructure.Services;
using MediatR;

namespace LlmToSql.Api.Features.Schema;

// ---------------------------------------------------------------------------
// Command
// ---------------------------------------------------------------------------

/// <summary>
/// Comando MediatR que invalida o cache do schema do banco de dados,
/// forçando uma nova leitura do <c>information_schema</c> na próxima requisição.
/// </summary>
public record RefreshSchemaCacheCommand : IRequest<string>;

// ---------------------------------------------------------------------------
// Handler
// ---------------------------------------------------------------------------

/// <summary>
/// Handler MediatR que remove o schema armazenado em cache via <see cref="DatabaseService"/>.
/// </summary>
/// <param name="database">Serviço de acesso ao banco de dados responsável pelo cache do schema.</param>
public sealed class RefreshSchemaCacheHandler(DatabaseService database)
    : IRequestHandler<RefreshSchemaCacheCommand, string>
{
    /// <summary>
    /// Processa o comando invalidando o cache e retornando uma mensagem de confirmação.
    /// </summary>
    /// <param name="request">Comando sem parâmetros adicionais.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação.</param>
    /// <returns>Mensagem de confirmação da invalidação do cache.</returns>
    public Task<string> Handle(RefreshSchemaCacheCommand request, CancellationToken cancellationToken)
    {
        database.InvalidateSchemaCache();
        return Task.FromResult("Cache de schema invalidado com sucesso.");
    }
}
