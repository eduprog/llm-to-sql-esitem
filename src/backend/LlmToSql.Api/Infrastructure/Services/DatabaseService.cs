using Dapper;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;
using System.Text;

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

        const string schemaSql = """
            SELECT
                t.table_name,
                c.column_name,
                c.data_type,
                c.is_nullable,
                CASE WHEN pk.column_name IS NOT NULL THEN 'YES' ELSE 'NO' END AS is_primary_key,
                fk.foreign_table_name,
                fk.foreign_column_name
            FROM information_schema.tables t
            JOIN information_schema.columns c
                ON t.table_name = c.table_name AND t.table_schema = c.table_schema
            LEFT JOIN (
                SELECT ku.table_name, ku.column_name
                FROM information_schema.table_constraints tc
                JOIN information_schema.key_column_usage ku
                    ON tc.constraint_name = ku.constraint_name AND tc.table_schema = ku.table_schema
                WHERE tc.constraint_type = 'PRIMARY KEY' AND tc.table_schema = 'public'
            ) pk ON t.table_name = pk.table_name AND c.column_name = pk.column_name
            LEFT JOIN (
                SELECT
                    kcu.table_name,
                    kcu.column_name,
                    ccu.table_name AS foreign_table_name,
                    ccu.column_name AS foreign_column_name
                FROM information_schema.table_constraints tc
                JOIN information_schema.key_column_usage kcu
                    ON tc.constraint_name = kcu.constraint_name AND tc.table_schema = kcu.table_schema
                JOIN information_schema.constraint_column_usage ccu
                    ON ccu.constraint_name = tc.constraint_name AND ccu.table_schema = tc.table_schema
                WHERE tc.constraint_type = 'FOREIGN KEY' AND tc.table_schema = 'public'
            ) fk ON t.table_name = fk.table_name AND c.column_name = fk.column_name
            WHERE t.table_schema = 'public' AND t.table_type = 'BASE TABLE'
            ORDER BY t.table_name, c.ordinal_position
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
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // Executa em transação somente-leitura para segurança adicional
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await using var cmd = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, transaction);
        await cmd.ExecuteNonQueryAsync();

        var results = new List<Dictionary<string, object?>>();

        await using var queryCmd = new NpgsqlCommand(sql + " LIMIT 1000", connection, transaction);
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

        await transaction.RollbackAsync();

        logger.LogInformation("Query executada com sucesso. {RowCount} linha(s) retornada(s).", results.Count);
        return (results, results.Count);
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
