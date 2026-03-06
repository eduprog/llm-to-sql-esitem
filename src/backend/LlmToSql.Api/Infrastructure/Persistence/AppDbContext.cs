using LlmToSql.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace LlmToSql.Api.Infrastructure.Persistence;

/// <summary>
/// Contexto do Entity Framework Core responsável pelo acesso ao banco PostgreSQL.
/// Gerencia o conjunto de entidades persistidas pela aplicação.
/// </summary>
/// <param name="options">Opções de configuração injetadas pelo contêiner de DI.</param>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>Conjunto de registros do histórico de consultas executadas.</summary>
    public DbSet<QueryHistory> QueryHistories => Set<QueryHistory>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<QueryHistory>(entity =>
        {
            entity.ToTable("query_histories");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Question).HasColumnName("question").IsRequired();
            entity.Property(e => e.GeneratedSql).HasColumnName("generated_sql");
            entity.Property(e => e.NaturalLanguageResponse).HasColumnName("natural_language_response");
            entity.Property(e => e.RawResultsJson).HasColumnName("raw_results_json");
            entity.Property(e => e.Success).HasColumnName("success");
            entity.Property(e => e.ErrorMessage).HasColumnName("error_message");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.ExecutionTimeMs).HasColumnName("execution_time_ms");
        });
    }
}
