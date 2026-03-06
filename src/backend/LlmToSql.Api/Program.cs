using FluentValidation;
using LlmToSql.Api.Common.Behaviors;
using LlmToSql.Api.Features.Export;
using LlmToSql.Api.Features.History;
using LlmToSql.Api.Features.Query;
using LlmToSql.Api.Features.Schema;
using LlmToSql.Api.Infrastructure.Llm;
using LlmToSql.Api.Infrastructure.Persistence;
using LlmToSql.Api.Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using Scalar.AspNetCore;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// QuestPDF — licença community (gratuita)
// ---------------------------------------------------------------------------
QuestPDF.Settings.License = LicenseType.Community;

// ---------------------------------------------------------------------------
// FluentValidation — cultura pt-BR para mensagens de erro padrão
// ---------------------------------------------------------------------------
ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("pt-BR");

// ---------------------------------------------------------------------------
// OpenAPI nativo do .NET 10
// ---------------------------------------------------------------------------
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Info.Title = "LLM to SQL API";
        doc.Info.Version = "v1";
        doc.Info.Description = "API que converte perguntas em linguagem natural em consultas SQL PostgreSQL via Claude (Anthropic).";
        return Task.CompletedTask;
    });
});

// ---------------------------------------------------------------------------
// EF Core — tabela de histórico no PostgreSQL
// ---------------------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------------------------------------------------------------------------
// Cache em memória — schema do banco
// ---------------------------------------------------------------------------
builder.Services.AddMemoryCache();

// ---------------------------------------------------------------------------
// HTTP client e serviços de infraestrutura
// ---------------------------------------------------------------------------

// Registra ILlmService com a implementação definida em Llm:Provider (Strategy Pattern).
// O timeout é elevado pois LLMs locais (Ollama) podem levar minutos para responder
// com schemas grandes — o default de 100s do HttpClient causaria "Exception while reading from stream".
var llmProvider = builder.Configuration["Llm:Provider"] ?? "Anthropic";
if (llmProvider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddHttpClient<ILlmService, OllamaLlmService>(client =>
        client.Timeout = TimeSpan.FromMinutes(10));
else
    builder.Services.AddHttpClient<ILlmService, AnthropicLlmService>(client =>
        client.Timeout = TimeSpan.FromMinutes(3));

builder.Services.AddScoped<DatabaseService>();
builder.Services.AddScoped<SqlValidatorService>();
builder.Services.AddScoped<ExportService>();

// ---------------------------------------------------------------------------
// MediatR — registra handlers a partir do assembly atual
// ---------------------------------------------------------------------------
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<Program>();

    // Pipeline: ValidationBehavior executa FluentValidation antes de cada handler
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
});

// ---------------------------------------------------------------------------
// FluentValidation — registra todos os validators do assembly
// ---------------------------------------------------------------------------
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// ---------------------------------------------------------------------------
// CORS — permite o frontend Nuxt (e outros origins configurados)
// ---------------------------------------------------------------------------
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:3000"];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("X-Total-Count", "X-Page", "X-Page-Size"));
});

// ---------------------------------------------------------------------------
// Build
// ---------------------------------------------------------------------------
var app = builder.Build();

// ---------------------------------------------------------------------------
// Garante que a tabela de histórico existe no banco
// ---------------------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.EnsureCreated();
}

// ---------------------------------------------------------------------------
// Middleware
// ---------------------------------------------------------------------------
if (app.Environment.IsDevelopment())
{
    // Expõe o documento OpenAPI em /openapi/v1.json
    app.MapOpenApi();

    // UI interativa do Scalar em /scalar/v1
    app.MapScalarApiReference();
}

app.UseCors();

// ---------------------------------------------------------------------------
// Endpoints — cada feature registra seus próprios endpoints via extension methods
// ---------------------------------------------------------------------------
app.MapQueryEndpoints();
app.MapHistoryEndpoints();
app.MapExportEndpoints();
app.MapSchemaEndpoints();

app.Run();
