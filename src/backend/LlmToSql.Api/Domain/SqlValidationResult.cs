namespace LlmToSql.Api.Domain;

/// <summary>
/// Resultado da validação de segurança de uma instrução SQL.
/// Indica se o SQL é considerado seguro (somente leitura) e, caso contrário, o motivo da rejeição.
/// </summary>
public class SqlValidationResult
{
    /// <summary>Indica se o SQL passou em todas as verificações de segurança.</summary>
    public bool IsValid { get; private set; }

    /// <summary>Mensagem descritiva do problema encontrado quando <see cref="IsValid"/> é <c>false</c>.</summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>Cria um resultado de validação bem-sucedida.</summary>
    /// <returns>Instância de <see cref="SqlValidationResult"/> com <see cref="IsValid"/> igual a <c>true</c>.</returns>
    public static SqlValidationResult Ok() => new() { IsValid = true };

    /// <summary>Cria um resultado de validação com falha.</summary>
    /// <param name="message">Mensagem descritiva do problema encontrado.</param>
    /// <returns>Instância de <see cref="SqlValidationResult"/> com <see cref="IsValid"/> igual a <c>false</c>.</returns>
    public static SqlValidationResult Fail(string message) => new() { IsValid = false, ErrorMessage = message };
}
