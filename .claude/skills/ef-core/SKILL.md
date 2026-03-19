---
name: ef-core
description: Skill para uso correto do Entity Framework Core 10 ou mais recentes com PostgreSQL. Cobre configuração de DbContext, mapeamento de entidades, migrations, relacionamentos, performance (No-Tracking, split queries, compiled queries) e integração com Vertical Slices.
triggers:
  - "entity framework"
  - "ef core"
  - "dbcontext"
  - "migration"
  - "mapeamento de entidade"
---

# Skill: Entity Framework Core 10

## Configuração do DbContext

### Convenções Obrigatórias
```csharp
protected override void ConfigureConventions(ModelConfigurationBuilder builder)
{
    // Todos DateTimeOffset mapeiam para timestamptz no PostgreSQL
    builder.Properties<DateTimeOffset>().HaveColumnType("timestamptz");
    // Enums como string no banco
    builder.Properties<Enum>().HaveConversion<string>();
}
```

## Mapeamento de Entidades

### Convenções

#### Nomenclatura — C# PascalCase → SQL snake_case (obrigatório)

Toda propriedade C# deve ter seu nome de coluna SQL definido explicitamente em snake_case. Nunca confiar no mapeamento automático do EF Core para nomes de coluna.

| Artefato | Padrão C# | Padrão SQL | Exemplo |
|---------|----------|-----------|---------|
| Tabela | `ProdutoPreco` | `produto_preco` | `builder.ToTable("produto_preco")` |
| PK | `Id` | `pk_{tabela}` | `HasName("pk_produto_preco")` |
| Coluna | `NomeCompleto` | `nome_completo` | `HasColumnName("nome_completo")` |
| FK | `ClienteId` | `fk_{tabela}_{coluna}` | `HasConstraintName("fk_pedidos_cliente_id")` |
| Índice único | — | `uq_{tabela}_{coluna}` | `HasDatabaseName("uq_usuarios_email")` |
| Índice comum | — | `idx_{tabela}_{coluna}` | `HasDatabaseName("idx_pedidos_status")` |

#### PK — UUID por padrão

```csharp
// ✅ UUID gerado no banco
builder.HasKey(e => e.Id).HasName("pk_{nome_da_entidade}");
builder.Property(e => e.Id)
    .HasColumnName("id")
    .HasDefaultValueSql("gen_random_uuid()");
```

> Usar `BIGSERIAL` apenas quando performance de insert em alta frequência exigir — e documentar o motivo.

#### Constraints sempre nomeadas explicitamente

```csharp
// ✅ FK com nome explícito
builder.HasOne(e => e.Cliente)
    .WithMany(c => c.Pedidos)
    .HasForeignKey(e => e.ClienteId)
    .HasConstraintName("fk_pedidos_cliente_id");

// ✅ Unique constraint com nome explícito
builder.HasIndex(e => e.Email)
    .IsUnique()
    .HasDatabaseName("uq_usuarios_email");

// ✅ Check constraint com nome explícito
builder.ToTable(t => t.HasCheckConstraint(
    "ck_produtos_preco_positivo",
    "preco > 0"
));
```

#### Estrutura completa de uma Configuration

```csharp
// ✅ Uma classe de configuração por entidade
public class {NomeDaEntidade}Configuration : IEntityTypeConfiguration<{NomeDaEntidade}>
{
    public void Configure(EntityTypeBuilder<{NomeDaEntidade}> builder)
    {
        builder.ToTable("{nome_da_entidade}");
        builder.HasKey(e => e.Id).HasName("pk_{nome_da_entidade}");

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(e => e.Nome)
            .HasColumnName("nome")
            .HasMaxLength(200)
            .IsRequired();

        // Índice parcial — excluir soft-deleted quando aplicável
        builder.HasIndex(e => e.Nome)
            .IsUnique()
            .HasFilter("deleted_on IS NULL")
            .HasDatabaseName("uq_{nome_da_entidade}_nome_active");
    }
}
```

---

## Auditoria e Soft Delete — Somente quando solicitado

Estes mapeamentos SOMENTE devem ser incluídos quando o usuário pedir explicitamente por "auditoria" ou "soft delete". Os nomes de coluna seguem o contrato das interfaces do framework Essencial e devem ser mapeados exatamente como abaixo.

### Auditoria (`IAuditableEntity`)

Propriedades da interface:

| Propriedade C# | Coluna SQL | Tipo .NET | Tipo SQL |
|---------------|-----------|-----------|---------|
| `CreatedBy` | `created_by` | `Guid` | `uuid NOT NULL` |
| `CreatedOn` | `created_on` | `DateTimeOffset` | `timestamptz NOT NULL DEFAULT NOW()` |
| `ModifiedBy` | `modified_by` | `Guid?` | `uuid NULL` |
| `ModifiedOn` | `modified_on` | `DateTimeOffset?` | `timestamptz NULL` |

```csharp
// Na Configuration da entidade — adicionar quando IAuditableEntity
builder.Property(e => e.CreatedBy)
    .HasColumnName("created_by")
    .IsRequired();

builder.Property(e => e.CreatedOn)
    .HasColumnName("created_on")
    .HasDefaultValueSql("NOW()")
    .IsRequired();

builder.Property(e => e.ModifiedBy)
    .HasColumnName("modified_by");

builder.Property(e => e.ModifiedOn)
    .HasColumnName("modified_on");
```

> O preenchimento de `CreatedBy`, `CreatedOn`, `ModifiedBy` e `ModifiedOn` é responsabilidade de um `SaveChangesInterceptor` ou override de `SaveChangesAsync` no DbContext — nunca setar manualmente no serviço.

### Soft Delete (`IDeletableEntity`)

Propriedades da interface:

| Propriedade C# | Coluna SQL | Tipo .NET | Tipo SQL |
|---------------|-----------|-----------|---------|
| `DeletedOn` | `deleted_on` | `DateTimeOffset?` | `timestamptz NULL` |
| `DeletedBy` | `deleted_by` | `Guid?` | `uuid NULL` |

```csharp
// Na Configuration da entidade — adicionar quando IDeletableEntity
builder.Property(e => e.DeletedOn)
    .HasColumnName("deleted_on");

builder.Property(e => e.DeletedBy)
    .HasColumnName("deleted_by");

// Query filter global — registros deletados ficam invisíveis por padrão
builder.HasQueryFilter(e => e.DeletedOn == null);
```

> O `HasQueryFilter` é obrigatório para entidades com soft delete. Para consultas que precisam ver registros deletados, usar `.IgnoreQueryFilters()`.

### Entidade com auditoria + soft delete (exemplo completo)

```csharp
public class ProdutoConfiguration : IEntityTypeConfiguration<Produto>
{
    public void Configure(EntityTypeBuilder<Produto> builder)
    {
        builder.ToTable("produtos");
        builder.HasKey(p => p.Id).HasName("pk_produtos");

        builder.Property(p => p.Id)
            .HasColumnName("id");

        builder.Property(p => p.Nome)
            .HasColumnName("nome")
            .HasMaxLength(200)
            .IsRequired();

        // Auditoria (IAuditableEntity)
        builder.Property(p => p.CreatedBy)
            .HasColumnName("created_by")
            .IsRequired();

        builder.Property(p => p.CreatedOn)
            .HasColumnName("created_on")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(p => p.ModifiedBy)
            .HasColumnName("modified_by");

        builder.Property(p => p.ModifiedOn)
            .HasColumnName("modified_on");

        // Soft delete (IDeletableEntity)
        builder.Property(p => p.DeletedOn)
            .HasColumnName("deleted_on");

        builder.Property(p => p.DeletedBy)
            .HasColumnName("deleted_by");

        builder.HasQueryFilter(p => p.DeletedOn == null);

        // Índices
        builder.HasIndex(p => p.Nome)
            .HasFilter("deleted_on IS NULL")
            .HasDatabaseName("uq_produtos_nome_active");
    }
}
```


## Padrões de Query

### Commands (escrita) — Tracking ON

```csharp
var user = await _db.Users.FindAsync(id, ct); // Tracking para update
user.UpdateEmail(newEmail);
await _db.SaveChangesAsync(ct);
```
### Queries (leitura) — Tracking OFF

```csharp
var users = await _db.Users
    .AsNoTracking()
    .Where(u => u.DeletedAt == null)
    .Select(u => new UserResponse(u.Id, u.Email)) // Projection — nunca retornar entidade
    .ToListAsync(ct);
```

## Checklist de Performance

- [ ] AsNoTracking() em todas as queries de leitura
- [ ] AsSplitQuery() em queries com múltiplos .Include() com coleções
- [ ] Select() com projection — nunca carregar entidade inteira para leitura
- [ ] Índices criados com CONCURRENTLY no PostgreSQL
- [ ] ExecuteUpdateAsync / ExecuteDeleteAsync para operações em lote


## Uso de repositório do EssencialFramework
O uso do repositório genérico do EssencialFramework é permitido, mas NUNCA deve ser injetado diretamente no endpoint. Ele deve ser encapsulado dentro de um serviço de domínio específico da feature, que é o responsável por orquestrar as operações de leitura e escrita usando o repositório. O endpoint deve depender apenas do serviço de domínio, mantendo a separação de responsabilidades e facilitando a manutenção e evolução do código. O EssencialFramework é uma camada de infraestrutura, e o serviço de domínio é a camada de negócio — o endpoint é a camada de apresentação. Cada camada deve depender apenas da camada imediatamente abaixo dela, seguindo os princípios de Clean Architecture. O package está em https://nuget.esistem.com.br:61438 package essencial.framework 

## Exemplo de serviço usando repositório do EssencialFramework:

```csharp
using eSistem.Api.Cadastros.Data.Contexts;
using eSistem.Api.Cadastros.Data.Models;

namespace eSistem.Api.Cadastros.Data.Repositories;

internal interface IPessoaClienteRepository : IEssencialRepository<PessoaCliente>;

internal class PessoaClienteRepository(ApiDbContext dbContext)
    : EssencialRepository<PessoaCliente>(dbContext),
        IPessoaClienteRepository;
```


## Exemplo de uso do Repositorio de cache 

```csharp
using eSistem.Api.Cadastros.Data.Models;

namespace eSistem.Api.Cadastros.Data.Repositories.Cache;

internal class PessoaClienteRepositoryCache(
    IPessoaClienteRepository decorated,
    IEssencialCacheService cacheService,
    IEssencialCacheInvalidationHandler cacheInvalidator
)
    : EssencialRepositoryCache<PessoaCliente>(decorated, cacheService, cacheInvalidator),
        IPessoaClienteRepository { }

```

## Exemplo injeção dependencia para uso do repositorio normal e cache

```csharp
builder.Services.AddDecorator<IPessoaClienteRepository, PessoaClienteRepository, PessoaClienteRepositoryCache>();
```



