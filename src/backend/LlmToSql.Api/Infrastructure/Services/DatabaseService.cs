using Dapper;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;
using System.Text;
using System.Text.RegularExpressions;

namespace LlmToSql.Api.Infrastructure.Services;

/// <summary>
/// Serviço de infraestrutura responsável pela conexão direta ao PostgreSQL via Dapper.
/// Gerencia a obtenção do schema (com cache) e a execução de queries somente leitura.
/// </summary>
/// <param name="configuration">Configurações da aplicação contendo a connection string.</param>
/// <param name="cache">Cache em memória para armazenar o schema entre requisições.</param>
/// <param name="logger">Logger para rastreamento de operações do banco de dados.</param>
public class DatabaseService(IConfiguration configuration, IMemoryCache cache, ILogger<DatabaseService> logger)
{
    private const string SchemaCacheKey = "db_schema";

    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não configurada.");

    /// <summary>
    /// Obtém a descrição textual do schema do banco de dados público PostgreSQL.
    /// O resultado é armazenado em cache por 10 minutos para reduzir consultas ao information_schema.
    /// </summary>
    /// <returns>String descritiva do schema com tabelas, colunas, tipos, PKs e FKs.</returns>
    public async Task<string> GetSchemaAsync()
    {
        if (cache.TryGetValue(SchemaCacheKey, out string? cached) && cached != null)
            return cached;

        // Usa pg_catalog em vez de information_schema — até 100x mais rápido.
        // O information_schema faz joins internos pesados em dezenas de system views
        // e pode levar minutos em bases com muitas tabelas/constraints, causando timeout no Npgsql.
        const string schemaSql = """
            SELECT
                cl.relname                                                AS table_name,
                att.attname                                               AS column_name,
                pg_catalog.format_type(att.atttypid, att.atttypmod)      AS data_type,
                CASE WHEN att.attnotnull THEN 'NO' ELSE 'YES' END        AS is_nullable,
                CASE WHEN pk.attnum IS NOT NULL THEN 'YES' ELSE 'NO' END AS is_primary_key,
                fk_ref.relname                                            AS foreign_table_name,
                fk_att.attname                                            AS foreign_column_name
            FROM pg_catalog.pg_class cl
            JOIN pg_catalog.pg_namespace ns
                ON ns.oid = cl.relnamespace
            JOIN pg_catalog.pg_attribute att
                ON att.attrelid = cl.oid
               AND att.attnum > 0
               AND NOT att.attisdropped
            LEFT JOIN (
                SELECT ix.indrelid, unnest(ix.indkey) AS attnum
                FROM pg_catalog.pg_index ix
                WHERE ix.indisprimary
            ) pk ON pk.indrelid = cl.oid AND pk.attnum = att.attnum
            LEFT JOIN pg_catalog.pg_constraint con
                ON con.conrelid = cl.oid
               AND con.contype = 'f'
               AND att.attnum = ANY(con.conkey)
            LEFT JOIN pg_catalog.pg_class fk_ref
                ON fk_ref.oid = con.confrelid
            LEFT JOIN pg_catalog.pg_attribute fk_att
                ON fk_att.attrelid = con.confrelid
               AND fk_att.attnum = con.confkey[array_position(con.conkey, att.attnum)]
            WHERE ns.nspname = 'public'
              AND cl.relkind = 'r'
            ORDER BY cl.relname, att.attnum
            """;

        await using var connection = new NpgsqlConnection(_connectionString);
        var rows = await connection.QueryAsync(schemaSql);

        var schema = BuildSchemaDescription(rows);

        cache.Set(SchemaCacheKey, schema, TimeSpan.FromMinutes(10));
        return schema;
    }

    /// <summary>
    /// Executa uma instrução SQL SELECT em uma transação somente-leitura no PostgreSQL.
    /// Aplica automaticamente um limite de 1000 linhas ao resultado.
    /// </summary>
    /// <param name="sql">Instrução SQL SELECT previamente validada pelo <c>SqlValidatorService</c>.</param>
    /// <returns>Tupla com a lista de resultados como dicionários e a contagem de linhas retornadas.</returns>
    public async Task<(List<Dictionary<string, object?>> Results, long RowCount)> ExecuteReadOnlyQueryAsync(string sql)
    {
        // Remove ponto-e-vírgula trailing que a LLM pode gerar ao final do SQL.
        // Ex: "SELECT * FROM t;" + " LIMIT 1000" → SQL inválido no PostgreSQL.
        sql = sql.TrimEnd(';', ' ', '\t', '\n', '\r');

        // Adiciona LIMIT somente se a query não possuir um já declarado.
        if (!Regex.IsMatch(sql, @"\bLIMIT\b", RegexOptions.IgnoreCase))
            sql += "\nLIMIT 1000";

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // Executa em transação somente-leitura para segurança adicional.
        // O try/finally garante o rollback mesmo quando o reader lança exceção.
        var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            await using var cmd = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, transaction);
            await cmd.ExecuteNonQueryAsync();

            var results = new List<Dictionary<string, object?>>();

            await using var queryCmd = new NpgsqlCommand(sql, connection, transaction);
            await using var reader = await queryCmd.ExecuteReaderAsync();

            var columns = Enumerable.Range(0, reader.FieldCount)
                .Select(i => reader.GetName(i))
                .ToList();

            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object?>();
                foreach (var col in columns)
                    row[col] = reader[col] is DBNull ? null : reader[col];
                results.Add(row);
            }

            // Fecha o reader explicitamente antes do rollback para evitar
            // "Exception while reading from stream" na disposição da transação.
            await reader.CloseAsync();

            logger.LogInformation("Query executada com sucesso. {RowCount} linha(s) retornada(s).", results.Count);
            return (results, results.Count);
        }
        finally
        {
            await transaction.RollbackAsync();
            await transaction.DisposeAsync();
        }
    }

    /// <summary>
    /// Remove o schema armazenado em cache, forçando uma nova leitura do information_schema na próxima requisição.
    /// </summary>
    public void InvalidateSchemaCache() => cache.Remove(SchemaCacheKey);

    /// <summary>
    /// Constrói a representação textual do schema a partir das linhas retornadas pelo information_schema.
    /// </summary>
    /// <param name="rows">Linhas dinâmicas retornadas pelo Dapper.</param>
    /// <returns>String formatada descrevendo todas as tabelas, colunas e relacionamentos.</returns>
    private static string BuildSchemaDescription(IEnumerable<dynamic> rows)
    {
        var sb = new StringBuilder();
        string? currentTable = null;

        foreach (var row in rows)
        {
            string tableName = row.table_name;
            if (tableName != currentTable)
            {
                if (currentTable != null) sb.AppendLine(");\n");
                sb.AppendLine($"TABLE {tableName} (");
                currentTable = tableName;
            }

            var pk = row.is_primary_key == "YES" ? " [PK]" : "";
            var nullable = row.is_nullable == "YES" ? " NULL" : " NOT NULL";
            var fk = row.foreign_table_name != null
                ? $" [FK -> {row.foreign_table_name}.{row.foreign_column_name}]"
                : "";

            sb.AppendLine($"  {row.column_name} {row.data_type}{nullable}{pk}{fk}");
        }

        if (currentTable != null) sb.AppendLine(");");
        return sb.ToString();
    }
}
