using LlmToSql.Api.Domain;
using System.Text.RegularExpressions;

namespace LlmToSql.Api.Infrastructure.Services;

/// <summary>
/// Serviço responsável pela validação de segurança de instruções SQL geradas pelo Claude.
/// Garante que apenas consultas SELECT de leitura sejam executadas no banco de dados.
/// </summary>
public class SqlValidatorService
{
    /// <summary>
    /// Lista de palavras-chave SQL proibidas que indicam operações de escrita ou chamadas perigosas ao sistema.
    /// </summary>
    private static readonly string[] ForbiddenKeywords =
    [
        "INSERT", "UPDATE", "DELETE", "DROP", "CREATE", "ALTER", "TRUNCATE",
        "GRANT", "REVOKE", "EXECUTE", "EXEC", "CALL", "COPY", "VACUUM",
        "ANALYZE", "CLUSTER", "REINDEX", "RESET", "LOCK",
        "pg_sleep", "pg_read_file", "pg_ls_dir", "pg_read_binary_file",
        "lo_import", "lo_export", "lo_unlink", "dblink", "pg_execute_server_program"
    ];

    /// <summary>
    /// Valida se a instrução SQL é segura para execução (somente leitura).
    /// Remove comentários antes de aplicar as verificações para prevenir ofuscação.
    /// </summary>
    /// <param name="sql">Instrução SQL a ser validada.</param>
    /// <returns>
    /// <see cref="SqlValidationResult"/> indicando se o SQL é válido.
    /// Em caso de falha, o resultado contém a mensagem de erro descritiva.
    /// </returns>
    public SqlValidationResult Validate(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return SqlValidationResult.Fail("SQL não pode ser vazio.");

        var normalized = RemoveComments(sql).Trim();

        if (!StartsWithSelect(normalized))
            return SqlValidationResult.Fail("Apenas consultas SELECT são permitidas.");

        foreach (var keyword in ForbiddenKeywords)
        {
            var pattern = $@"\b{Regex.Escape(keyword)}\b";
            if (Regex.IsMatch(normalized, pattern, RegexOptions.IgnoreCase))
                return SqlValidationResult.Fail($"Operação não permitida detectada: '{keyword}'. Apenas consultas de leitura são autorizadas.");
        }

        return SqlValidationResult.Ok();
    }

    /// <summary>
    /// Remove comentários SQL de linha (--) e de bloco (/* */) do texto fornecido.
    /// </summary>
    /// <param name="sql">Texto SQL original com possíveis comentários.</param>
    /// <returns>Texto SQL sem comentários.</returns>
    private static string RemoveComments(string sql)
    {
        sql = Regex.Replace(sql, @"--[^\r\n]*", " ");
        sql = Regex.Replace(sql, @"/\*.*?\*/", " ", RegexOptions.Singleline);
        return sql;
    }

    /// <summary>
    /// Verifica se a instrução SQL começa com SELECT ou WITH ... SELECT (CTEs).
    /// </summary>
    /// <param name="sql">Texto SQL sem comentários.</param>
    /// <returns><c>true</c> se a instrução iniciar com SELECT ou CTE válida; <c>false</c> caso contrário.</returns>
    private static bool StartsWithSelect(string sql)
    {
        var pattern = @"^\s*(WITH\b.*?\bSELECT\b|SELECT\b)";
        return Regex.IsMatch(sql, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);
    }
}
