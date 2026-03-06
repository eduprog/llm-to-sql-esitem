using FluentValidation;
using MediatR;

namespace LlmToSql.Api.Common.Behaviors;

/// <summary>
/// Behavior de pipeline do MediatR que executa automaticamente os validadores FluentValidation
/// antes de cada handler ser invocado. Lança <see cref="ValidationException"/> se houver falhas de validação.
/// </summary>
/// <typeparam name="TRequest">Tipo da requisição MediatR (Command ou Query).</typeparam>
/// <typeparam name="TResponse">Tipo da resposta esperada pelo handler.</typeparam>
/// <param name="validators">Coleção de validadores registrados para o tipo <typeparamref name="TRequest"/>.</param>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    /// <summary>
    /// Intercepta a requisição, executa todos os validadores registrados e prossegue para o próximo
    /// behavior ou handler somente se não houver erros de validação.
    /// </summary>
    /// <param name="request">Instância da requisição a ser validada.</param>
    /// <param name="next">Delegado que representa o próximo behavior ou handler no pipeline.</param>
    /// <param name="cancellationToken">Token de cancelamento da operação.</param>
    /// <returns>Resposta produzida pelo handler subsequente.</returns>
    /// <exception cref="ValidationException">
    /// Lançada quando um ou mais validadores reportam falhas de validação.
    /// </exception>
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);

        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(result => result.Errors)
            .Where(f => f != null)
            .ToList();

        if (failures.Count != 0)
            throw new ValidationException(failures);

        return await next();
    }
}
