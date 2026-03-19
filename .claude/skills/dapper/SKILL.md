
---
name: dapper
description: Skill para uso de Dapper em queries de leitura (CQRS read side), relatórios e operações analíticas. Cobre conexão com PostgreSQL, queries parametrizadas, mapeamento de tipos customizados, multi-mapping e boas práticas de segurança (SQL injection prevention).
triggers:
  - "dapper"
  - "query de leitura"
  - "relatório"
  - "sql direto"
  - "read model"
---

# Skill: Dapper — Read Side

## Quando Usar Dapper (e não EF Core)
- Queries de leitura complexas (CQRS Query side)
- Relatórios com agregações e JOINs complexos
- Performance crítica onde o SQL gerado pelo EF não é satisfatório
- Stored procedures ou views materializadas

## Configuração

### Extensão de Conexão
```csharp
// ✅ Sempre usar IDbConnectionFactory — nunca injetar IDbConnection diretamente
public interface IDbConnectionFactory
{
    Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken ct = default);
}

public class NpgsqlConnectionFactory(string connectionString) : IDbConnectionFactory
{
    public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken ct = default)
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        return connection;
    }
}
```

## Boas Práticas
- **Queries parametrizadas** — NUNCA concatenar strings para construir SQL

Exemplo:
```csharp
public async Task<UserResponse?> GetByIdAsync(Guid id, CancellationToken ct)
{
    using var conn = await _factory.CreateOpenConnectionAsync(ct);
    
    const string sql = """
        SELECT 
            u.id,
            u.email,
            u.full_name AS fullname,
            u.created_at AS createdat
        FROM users u
        WHERE u.id = @Id
          AND u.deleted_at IS NULL
        """;
        
    return await conn.QuerySingleOrDefaultAsync<UserResponse>(sql, new { Id = id });
}
```

## Multi-Mapping para Relacionamentos
```csharp 
const string sql = """
    SELECT o.id, o.total, u.id, u.email
    FROM orders o
    INNER JOIN users u ON o.user_id = u.id
    WHERE o.id = @Id
    """;

var order = (await conn.QueryAsync<Order, User, Order>(
    sql,
    (order, user) => { order.User = user; return order; },
    new { Id = id },
    splitOn: "id"
)).FirstOrDefault();
```

## Regras de segurança
NUNCA concatenar strings para montar SQL — SEMPRE parâmetros @NomeParametro
NUNCA usar DynamicParameters sem sanitização para nomes de colunas dinâmicas
SEMPRE using na conexão para garantir retorno ao pool

## Mapeamento snake_case -> pascalcase
```csharp
// Registrar globalmente no startup
DefaultTypeMap.MatchNamesWithUnderscores = true;
```

