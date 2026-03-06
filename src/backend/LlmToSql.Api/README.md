# LLM to SQL — Backend API

> API .NET 10 que converte perguntas em linguagem natural em consultas SQL PostgreSQL via IA (Anthropic Claude ou Ollama), executa somente leitura no banco de dados e retorna a resposta formatada em portugues brasileiro.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet)
![C# 13](https://img.shields.io/badge/C%23-13-239120?style=flat-square&logo=csharp)
![MediatR](https://img.shields.io/badge/MediatR-12.4-ff6347?style=flat-square)
![EF Core](https://img.shields.io/badge/EF%20Core-9.0-orange?style=flat-square)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-14%2B-336791?style=flat-square&logo=postgresql)
![FluentValidation](https://img.shields.io/badge/FluentValidation-11.11-brightgreen?style=flat-square)
![QuestPDF](https://img.shields.io/badge/QuestPDF-2024.10-blue?style=flat-square)

---

## Sumario

1. [Visao Geral da Arquitetura](#-visao-geral-da-arquitetura)
2. [Tecnologias e Pacotes NuGet](#-tecnologias-e-pacotes-nuget)
3. [Provedores de LLM — Strategy Pattern](#-provedores-de-llm--strategy-pattern)
4. [Seguranca — Somente Leitura](#-seguranca--somente-leitura)
5. [Vertical Slices — Features](#-vertical-slices--features)
6. [Pipeline MediatR](#-pipeline-mediatr)
7. [Configuracao e Setup](#-configuracao-e-setup)
8. [Endpoints da API](#-endpoints-da-api)
9. [Exemplo de Uso com curl](#-exemplo-de-uso-com-curl)
10. [Cache de Schema](#-cache-de-schema)
11. [Variaveis de Configuracao](#-variaveis-de-configuracao)

---

## 🏗️ Visao Geral da Arquitetura

O projeto adota **Clean Architecture** organizada em **Vertical Slices**: cada funcionalidade agrupa, em uma unica pasta, o Command/Query MediatR, o Validator FluentValidation, o Handler e o Endpoint Minimal API. Nao ha camadas horizontais compartilhadas de application ou presentation — apenas contratos de dominio e infraestrutura reutilizados por todas as features.

### Estrutura Real de Pastas

```
LlmToSql.Api/
├── Program.cs                            # Composicao raiz: DI, middleware, roteamento
│
├── Domain/                               # Modelos de dominio e value objects
│   ├── QueryHistory.cs                   # Entidade persistida no banco (historico)
│   ├── QueryResponse.cs                  # DTO de resposta compartilhado entre features
│   ├── SqlValidationResult.cs            # Value object resultado da validacao de seguranca SQL
│   └── ExportFormat.cs                   # Enum: Pdf | Html | Markdown
│
├── Common/
│   └── Behaviors/
│       └── ValidationBehavior.cs         # Pipeline behavior: FluentValidation antes do handler
│
├── Features/                             # Vertical Slices — uma pasta por feature
│   ├── Query/
│   │   ├── ExecuteQuery.cs               # Command + Validator + Handler + SqlValidationException
│   │   └── ExecuteQueryEndpoint.cs       # Endpoint: POST /api/query
│   │
│   ├── History/
│   │   ├── GetHistory.cs                 # Query paginada + PagedResult<T> + Handler
│   │   ├── GetHistoryById.cs             # Query por ID + Handler
│   │   ├── DeleteHistory.cs              # Command de exclusao + Handler
│   │   └── HistoryEndpoints.cs           # Endpoints: GET /api/history, GET /api/history/{id}, DELETE /api/history/{id}
│   │
│   ├── Export/
│   │   ├── ExportQuery.cs                # Query + ExportResult (record) + Handler
│   │   └── ExportEndpoints.cs            # Endpoints: GET /api/export/{id}/pdf|html|markdown
│   │
│   └── Schema/
│       ├── GetSchema.cs                  # Query + Handler (schema com cache)
│       ├── RefreshSchemaCache.cs         # Command + Handler (invalida cache)
│       └── SchemaEndpoints.cs            # Endpoints: GET /api/schema, POST /api/schema/refresh
│
├── Infrastructure/                       # Implementacoes tecnicas (detalhes de infraestrutura)
│   ├── Llm/
│   │   ├── ILlmService.cs                # Contrato do Strategy Pattern para provedores LLM
│   │   ├── AnthropicLlmService.cs        # Implementacao via API Anthropic (Claude)
│   │   └── OllamaLlmService.cs           # Implementacao via servidor Ollama local
│   │
│   ├── Persistence/
│   │   └── AppDbContext.cs               # DbContext EF Core — tabela query_histories
│   │
│   └── Services/
│       ├── DatabaseService.cs            # Dapper + Npgsql: schema (com cache) e execucao read-only
│       ├── SqlValidatorService.cs        # Validacao textual de seguranca do SQL gerado
│       └── ExportService.cs              # QuestPDF (PDF), Markdig+HTML, Markdown puro
│
└── Migrations/                           # Migrations EF Core geradas pelo dotnet ef
    └── 20260306183451_inicial.cs         # Criacao da tabela query_histories
```

### Fluxo de uma Requisicao

```
Cliente HTTP
    │
    │  POST /api/query  { "question": "Liste as 10 ultimas vendas do cliente Eduardo" }
    ▼
ExecuteQueryEndpoint  (Minimal API — ISender.Send)
    │
    ▼
ValidationBehavior<ExecuteQueryCommand, QueryResponse>  (Pipeline MediatR)
    │  FluentValidation: question nao vazia, maximo 2000 caracteres
    ▼
ExecuteQueryHandler  (IRequestHandler)
    │
    ├─ 1. DatabaseService.GetSchemaAsync()
    │       └─► IMemoryCache (TTL 10 min) ──MISS──► information_schema via Dapper/Npgsql
    │
    ├─ 2. ILlmService.GenerateSqlAsync(question, schema)
    │       └─► AnthropicLlmService ──► POST api.anthropic.com/v1/messages  (Claude)
    │           ou OllamaLlmService  ──► POST localhost:11434/api/chat       (local)
    │
    ├─ 3. SqlValidatorService.Validate(sql)
    │       └─► Remove comentarios, verifica SELECT/WITH, bloqueia DML/DDL/funcoes perigosas
    │
    ├─ 4. DatabaseService.ExecuteReadOnlyQueryAsync(sql)
    │       └─► NpgsqlConnection
    │               BEGIN TRANSACTION ISOLATION LEVEL SERIALIZABLE
    │               SET TRANSACTION READ ONLY
    │               SELECT ... LIMIT 1000
    │               ROLLBACK
    │
    ├─ 5. ILlmService.FormatResultsAsync(question, sql, resultsJson, rowCount)
    │       └─► Mesmo provedor ativo — formata resultados em Markdown (pt-BR)
    │
    └─ 6. AppDbContext.SaveChangesAsync()
            └─► INSERT INTO query_histories (EF Core + Npgsql)
    │
    ▼
200 OK  QueryResponse { id, question, generatedSql, naturalLanguageResponse, ... }
```

---

## 📦 Tecnologias e Pacotes NuGet

| Pacote | Versao | Finalidade |
|--------|--------|------------|
| `.NET 10` + `ASP.NET Core Minimal API` | 10.0 | Runtime, SDK e framework HTTP sem controllers |
| `C# 13` | 13 | Primary constructors, records, raw string literals, collection expressions |
| `MediatR` | 12.4.1 | CQRS e Mediator pattern — desacopla endpoints de handlers |
| `FluentValidation` | 11.11.0 | Validacao declarativa com mensagens em pt-BR |
| `FluentValidation.DependencyInjectionExtensions` | 11.11.0 | Registro automatico de validators via `AddValidatorsFromAssemblyContaining` |
| `Microsoft.AspNetCore.OpenApi` | 10.0.3 | Geracao nativa do documento OpenAPI 3.x no .NET 10 (sem Swashbuckle) |
| `Scalar.AspNetCore` | 2.4.4 | UI interativa moderna para explorar a API em `/scalar/v1` |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 9.0.2 | Provider EF Core para PostgreSQL (persistencia do historico) |
| `Microsoft.EntityFrameworkCore.Design` | 9.0.0 | Scaffolding e migrations EF Core (somente build/dev) |
| `Npgsql` | 9.0.2 | Driver ADO.NET puro para execucao de queries dinamicas e schema |
| `Dapper` | 2.1.35 | Micro-ORM para leitura do `information_schema` com SQL raw |
| `QuestPDF` | 2024.10.4 | Geracao de documentos PDF formatados (licenca Community gratuita) |
| `Markdig` | 0.37.0 | Conversao de Markdown para HTML nos relatorios exportados |

---

## 🤖 Provedores de LLM — Strategy Pattern

### A Interface `ILlmService`

Toda a comunicacao com modelos de linguagem passa pela interface `ILlmService`, localizada em `Infrastructure/Llm/ILlmService.cs`. Ela define dois metodos que representam as duas etapas do fluxo de uma consulta:

```csharp
// Etapa 1: gera uma instrucao SELECT a partir da pergunta e do schema do banco
Task<string> GenerateSqlAsync(
    string question,
    string databaseSchema,
    CancellationToken cancellationToken = default);

// Etapa 2: formata os resultados da query em linguagem natural (Markdown, pt-BR)
Task<string> FormatResultsAsync(
    string question,
    string sql,
    string resultsJson,
    long rowCount,
    CancellationToken cancellationToken = default);
```

Os handlers MediatR dependem **apenas** de `ILlmService` — nunca das implementacoes concretas. Isso garante que a troca de provedor nao exija nenhuma alteracao nos handlers, endpoints ou validadores.

### Comparativo dos Provedores

| Caracteristica | `AnthropicLlmService` | `OllamaLlmService` |
|----------------|----------------------|-------------------|
| **Endpoint** | `https://api.anthropic.com/v1/messages` | `{Ollama:BaseUrl}/api/chat` |
| **Autenticacao** | Header `x-api-key` + `anthropic-version: 2023-06-01` | Nenhuma (servidor local) |
| **Modelo padrao** | `claude-opus-4-6` | `llama3.2` |
| **Formato de request** | `{ model, max_tokens, system, messages[] }` | `{ model, messages: [{role,content}], stream: false }` |
| **Campo da resposta** | `content[0].text` | `message.content` |
| **Privacidade** | Dados enviados para a nuvem Anthropic | Totalmente local, sem trafego externo |
| **Custo** | Por token (API paga) | Gratuito (roda no hardware local) |
| **Velocidade** | Alta (servidores dedicados Anthropic) | Depende do hardware local e do modelo |
| **Qualidade do SQL gerado** | Excelente (Claude Opus) | Variavel conforme o modelo escolhido |

### Configurando Cada Provedor

**Anthropic (padrao):**

```json
{
  "Llm": { "Provider": "Anthropic" },
  "Anthropic": {
    "ApiKey": "sk-ant-sua-chave-aqui",
    "Model": "claude-opus-4-6",
    "MaxTokens": 4096
  }
}
```

**Ollama (local / privado):**

```json
{
  "Llm": { "Provider": "Ollama" },
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "Model": "llama3.2",
    "MaxTokens": 4096
  }
}
```

### Como Trocar de Provedor

Basta alterar **uma unica chave** no `appsettings.json`:

```json
"Llm": { "Provider": "Ollama" }
```

Nenhum codigo precisa ser modificado. O `Program.cs` registra a implementacao correta no container de DI com base nessa chave:

```csharp
var llmProvider = builder.Configuration["Llm:Provider"] ?? "Anthropic";

if (llmProvider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddHttpClient<ILlmService, OllamaLlmService>();
else
    builder.Services.AddHttpClient<ILlmService, AnthropicLlmService>();
```

### Como Adicionar um Novo Provedor (3 Passos)

**Passo 1 — Criar a classe** em `Infrastructure/Llm/`, por exemplo `AzureOpenAiLlmService.cs`:

```csharp
public sealed class AzureOpenAiLlmService(HttpClient httpClient, IConfiguration configuration)
    : ILlmService
{
    public async Task<string> GenerateSqlAsync(...) { /* chamada a Azure OpenAI */ }
    public async Task<string> FormatResultsAsync(...) { /* chamada a Azure OpenAI */ }
}
```

**Passo 2 — Implementar a interface** `ILlmService` com os dois metodos (`GenerateSqlAsync` e `FormatResultsAsync`) usando a API do novo provedor.

**Passo 3 — Registrar no `Program.cs`** adicionando um `else if` no bloco de registro:

```csharp
else if (llmProvider.Equals("AzureOpenAI", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddHttpClient<ILlmService, AzureOpenAiLlmService>();
```

Nenhuma outra alteracao e necessaria — handlers, endpoints e validadores permanecem intocados.

---

## 🔒 Seguranca — Somente Leitura

A API implementa **tres camadas independentes** de protecao para garantir que nenhuma operacao de escrita seja executada no banco de dados alvo, mesmo que o modelo de linguagem gere SQL malicioso.

### Camada 1 — `SqlValidatorService` (Validacao Textual)

Antes de qualquer execucao, o SQL gerado pelo modelo passa pelo `SqlValidatorService`. O servico:

1. **Remove comentarios** SQL de linha (`--`) e de bloco (`/* */`) para prevenir ofuscacao de comandos perigosos escondidos em comentarios
2. **Verifica a instrucao inicial**: aceita apenas `SELECT` ou CTEs (`WITH ... SELECT`). Qualquer outra instrucao e rejeitada imediatamente com mensagem descritiva
3. **Faz scan por palavras-chave proibidas** usando regex com `\b` (word boundary) para evitar falsos positivos em nomes de colunas

**Keywords DML/DDL bloqueadas:**

| Categoria | Palavras-chave bloqueadas |
|-----------|--------------------------|
| DML (escrita de dados) | `INSERT`, `UPDATE`, `DELETE` |
| DDL (estrutura) | `CREATE`, `ALTER`, `DROP`, `TRUNCATE` |
| DCL (privilegios) | `GRANT`, `REVOKE` |
| Execucao de codigo | `EXECUTE`, `EXEC`, `CALL` |
| Operacoes de sistema | `COPY`, `VACUUM`, `ANALYZE`, `CLUSTER`, `REINDEX`, `RESET`, `LOCK` |

**Funcoes PostgreSQL perigosas bloqueadas:**

| Funcao | Risco |
|--------|-------|
| `pg_sleep` | Denial of service por bloqueio de conexao |
| `pg_read_file` | Leitura arbitraria de arquivos no filesystem do servidor |
| `pg_ls_dir` | Listagem de diretorios no servidor PostgreSQL |
| `pg_read_binary_file` | Leitura binaria de arquivos no servidor |
| `lo_import` | Importacao de arquivos para Large Objects no banco |
| `lo_export` | Exportacao de Large Objects para o filesystem do servidor |
| `lo_unlink` | Exclusao de Large Objects |
| `dblink` | Conexao a outros servidores/bancos PostgreSQL |
| `pg_execute_server_program` | Execucao arbitraria de programas no servidor |

### Camada 2 — Transacao `READ ONLY` via Npgsql

Mesmo que o `SqlValidatorService` fosse contornado, o banco recusaria qualquer escrita porque a execucao ocorre dentro de uma transacao PostgreSQL explicitamente marcada como somente leitura:

```csharp
await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
await using var cmd = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, transaction);
await cmd.ExecuteNonQueryAsync();
// ... execucao da query do usuario ...
await transaction.RollbackAsync(); // sempre rollback, nunca commit
```

O PostgreSQL rejeita com erro qualquer tentativa de escrita dentro dessa transacao:
`ERROR: cannot execute INSERT in a read-only transaction`

Alem disso, a transacao e **sempre finalizada com `RollbackAsync()`** — nao existe `CommitAsync()` no fluxo.

### Camada 3 — Usuario de Banco com GRANT SELECT Apenas

A terceira camada e operacional: usar na connection string um usuario PostgreSQL que possui **somente permissao SELECT** nas tabelas de dados. Mesmo que as duas camadas anteriores fossem comprometidas, o banco rejeitaria qualquer operacao de escrita no nivel de autorizacao de usuario.

---

## 🗂️ Vertical Slices — Features

Cada feature e uma unidade autossuficiente: tudo o que pertence a uma funcionalidade esta na mesma pasta, sem dependencias entre features.

### Feature: Query (`Features/Query/`)

| Arquivo | Conteudo |
|---------|----------|
| `ExecuteQuery.cs` | `ExecuteQueryCommand` (record IRequest), `ExecuteQueryValidator` (FluentValidation), `ExecuteQueryHandler` (IRequestHandler), `SqlValidationException` |
| `ExecuteQueryEndpoint.cs` | Extension method `MapQueryEndpoints()` — registra `POST /api/query` |

**Responsabilidade do handler:** orquestrar o fluxo completo em 6 etapas — obter schema (cache), gerar SQL via LLM, validar seguranca, executar no banco em transacao read-only, formatar resultado em pt-BR e persistir o historico. Em qualquer falha, persiste o registro de historico com `Success = false` antes de relançar a excecao para o endpoint.

### Feature: History (`Features/History/`)

| Arquivo | Conteudo |
|---------|----------|
| `GetHistory.cs` | `GetHistoryQuery` (record IRequest), `PagedResult<T>` (record generico), `GetHistoryHandler` |
| `GetHistoryById.cs` | `GetHistoryByIdQuery`, `GetHistoryByIdHandler` |
| `DeleteHistory.cs` | `DeleteHistoryCommand`, `DeleteHistoryHandler` |
| `HistoryEndpoints.cs` | Extension method `MapHistoryEndpoints()` — registra GET listagem, GET por ID e DELETE |

**Responsabilidade dos handlers:** acesso direto ao `AppDbContext` via EF Core. O `GetHistoryHandler` aplica paginacao no banco com `Skip()`/`Take()` e injeta os metadados de paginacao nos headers HTTP (`X-Total-Count`, `X-Page`, `X-Page-Size`). O `DeleteHistoryHandler` retorna `bool` — `true` se excluiu, `false` se nao encontrou — para que o endpoint decida entre `204 No Content` e `404 Not Found`.

### Feature: Export (`Features/Export/`)

| Arquivo | Conteudo |
|---------|----------|
| `ExportQuery.cs` | `ExportResult` (record com bytes, content-type e nome do arquivo), `ExportHistoryQuery`, `ExportHistoryHandler` |
| `ExportEndpoints.cs` | Extension method `MapExportEndpoints()` — registra os tres endpoints de download |

**Responsabilidade do handler:** buscar o `QueryHistory` pelo ID, delegar ao `ExportService` a geracao do arquivo no formato solicitado via pattern `switch expression` e retornar um `ExportResult`. O endpoint usa `Results.File()` para fazer o download direto com o nome correto do arquivo.

### Feature: Schema (`Features/Schema/`)

| Arquivo | Conteudo |
|---------|----------|
| `GetSchema.cs` | `GetSchemaQuery`, `GetSchemaHandler` |
| `RefreshSchemaCache.cs` | `RefreshSchemaCacheCommand`, `RefreshSchemaCacheHandler` |
| `SchemaEndpoints.cs` | Extension method `MapSchemaEndpoints()` — registra GET e POST de refresh |

**Responsabilidade dos handlers:** o `GetSchemaHandler` delega ao `DatabaseService.GetSchemaAsync()`, que usa `IMemoryCache` com TTL de 10 minutos. O `RefreshSchemaCacheHandler` chama `DatabaseService.InvalidateSchemaCache()`, removendo a chave `db_schema` do cache para forcar nova leitura na proxima requisicao.

---

## ⚙️ Pipeline MediatR

### `ValidationBehavior<TRequest, TResponse>`

Registrado globalmente no `Program.cs` como `IPipelineBehavior<,>`, o `ValidationBehavior` intercepta **todos** os commands e queries MediatR antes de chegarem ao handler:

```
Request ──► ValidationBehavior ──► Handler ──► Response
                   │
            (se houver falhas)
                   │
              ValidationException
                   │
              422 Unprocessable Entity
```

**Funcionamento interno:**

1. Coleta todos os `IValidator<TRequest>` registrados no DI para o tipo da requisicao
2. Se nao ha nenhum validator registrado para o tipo, passa direto para o handler (sem overhead)
3. Executa todos os validators e agrega todas as falhas de todos eles (via `SelectMany`)
4. Se houver pelo menos uma falha, lanca `ValidationException` com a lista completa de erros
5. Somente se a lista de falhas estiver vazia chama `next()` — o proximo behavior ou o handler

### Como Erros de Validacao sao Propagados

O `ValidationException` e capturado no endpoint e convertido em resposta HTTP `422 Unprocessable Entity` com body JSON agrupado por propriedade:

```json
{
  "erros": {
    "Question": [
      "A pergunta nao pode ser vazia."
    ]
  }
}
```

As mensagens de erro padrao do FluentValidation sao emitidas em **portugues brasileiro** porque o `Program.cs` configura globalmente:

```csharp
ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("pt-BR");
```

---

## 🚀 Configuracao e Setup

### Pre-requisitos

| Requisito | Versao Minima | Observacao |
|-----------|---------------|------------|
| .NET SDK | 10.0 | Download em [dot.net](https://dot.net) |
| PostgreSQL | 14+ | Banco de dados principal para dados do usuario e historico |
| Chave Anthropic | — | Necessaria apenas se `Llm:Provider` = `Anthropic` |
| Ollama | Qualquer | Necessario apenas se `Llm:Provider` = `Ollama` |

### Criando o Usuario Readonly no PostgreSQL

Execute os comandos abaixo conectado como superusuario, substituindo os valores pelos do seu ambiente:

```sql
-- Cria o usuario dedicado de somente leitura
CREATE USER llm_readonly WITH PASSWORD 'senha_segura';

-- Permite conexao ao banco de dados alvo
GRANT CONNECT ON DATABASE seu_banco TO llm_readonly;

-- Permite uso do schema public
GRANT USAGE ON SCHEMA public TO llm_readonly;

-- Concede SELECT em todas as tabelas existentes
GRANT SELECT ON ALL TABLES IN SCHEMA public TO llm_readonly;

-- Garante SELECT em tabelas criadas no futuro pelo owner padrao
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT ON TABLES TO llm_readonly;
```

> Em desenvolvimento o usuario `postgres` pode ser usado, mas nunca em producao. O usuario de historico (tabela `query_histories`) pode ser separado do usuario de dados — nesse caso, use dois DbContexts ou a mesma connection string com permissao de escrita apenas na tabela `query_histories`.

### appsettings.json — Configuracao Completa

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=meu_banco;Username=llm_readonly;Password=senha_segura"
  },
  "Llm": {
    "Provider": "Anthropic"
  },
  "Anthropic": {
    "ApiKey": "sk-ant-sua-chave-anthropic-aqui",
    "Model": "claude-opus-4-6",
    "MaxTokens": 4096
  },
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "Model": "llama3.2",
    "MaxTokens": 4096
  },
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:3000",
      "https://meu-frontend.com"
    ]
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### Executando a Aplicacao

```bash
# Navegue ate o diretorio do projeto
cd src/backend/LlmToSql.Api

# Restaura dependencias NuGet
dotnet restore

# Executa em modo Development (EnsureCreated cria a tabela automaticamente)
dotnet run
```

**URLs disponíveis em modo Development:**

| Recurso | URL |
|---------|-----|
| API (HTTP) | `http://localhost:60588` |
| API (HTTPS) | `https://localhost:60587` |
| Documentacao Scalar UI | `https://localhost:60587/scalar/v1` |
| Documento OpenAPI JSON | `https://localhost:60587/openapi/v1.json` |

> A tabela `query_histories` e criada automaticamente no primeiro start via `dbContext.Database.EnsureCreated()` — nao e necessario rodar `dotnet ef database update` em desenvolvimento.

### Executando com Ollama

```bash
# Garanta que o servidor Ollama esta rodando
ollama serve

# Baixe o modelo desejado
ollama pull llama3.2

# Altere o provider no appsettings.json:
# "Llm": { "Provider": "Ollama" }

# Inicie a API normalmente
dotnet run
```

---

## 📋 Endpoints da API

### Visao Geral

| Metodo | Rota | Tag | Descricao |
|--------|------|-----|-----------|
| `POST` | `/api/query` | Consultas | Converte linguagem natural em SQL e executa no banco |
| `GET` | `/api/history` | Historico | Lista historico de consultas paginado |
| `GET` | `/api/history/{id}` | Historico | Busca um registro de historico por GUID |
| `DELETE` | `/api/history/{id}` | Historico | Remove permanentemente um registro |
| `GET` | `/api/export/{id}/pdf` | Exportacao | Baixa relatorio da consulta em PDF (QuestPDF) |
| `GET` | `/api/export/{id}/html` | Exportacao | Baixa relatorio em HTML estilizado (Markdig) |
| `GET` | `/api/export/{id}/markdown` | Exportacao | Baixa relatorio em Markdown puro |
| `GET` | `/api/schema` | Schema | Retorna descricao do schema PostgreSQL (com cache) |
| `POST` | `/api/schema/refresh` | Schema | Invalida o cache do schema |

---

### POST /api/query

Recebe uma pergunta em linguagem natural, gera o SQL via LLM, valida a seguranca, executa no PostgreSQL em transacao somente leitura e retorna a resposta formatada em pt-BR. O resultado e persistido automaticamente no historico.

**Request Body:**

```json
{
  "question": "Liste as 10 ultimas vendas do cliente Eduardo Moreira"
}
```

| Campo | Tipo | Obrigatorio | Restricoes |
|-------|------|-------------|------------|
| `question` | `string` | Sim | Nao vazio; maximo de 2000 caracteres |

**Responses:**

| Status | Descricao |
|--------|-----------|
| `200 OK` | Consulta executada com sucesso — retorna `QueryResponse` completo |
| `422 Unprocessable Entity` | Falha de validacao do campo `question` OU SQL inseguro gerado pela IA |
| `500 Internal Server Error` | Erro inesperado (falha na API do LLM, conexao com banco, etc.) |

**Exemplo de Response 200:**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "question": "Liste as 10 ultimas vendas do cliente Eduardo Moreira",
  "generatedSql": "SELECT v.id, v.data_venda, v.valor_total, v.status FROM vendas v JOIN clientes c ON c.id = v.cliente_id WHERE c.nome ILIKE '%Eduardo Moreira%' ORDER BY v.data_venda DESC LIMIT 10",
  "naturalLanguageResponse": "## Ultimas 10 Vendas de Eduardo Moreira\n\nEncontrei **10 vendas** registradas para o cliente Eduardo Moreira...",
  "success": true,
  "errorMessage": null,
  "createdAt": "2026-03-06T18:34:51.000Z",
  "executionTimeMs": 3842
}
```

**Exemplo de Response 422 — campo invalido:**

```json
{
  "erros": {
    "Question": ["A pergunta nao pode ser vazia."]
  }
}
```

**Exemplo de Response 422 — SQL inseguro:**

```json
{
  "erro": "Operacao nao permitida detectada: 'DROP'. Apenas consultas de leitura sao autorizadas.",
  "sqlGerado": "DROP TABLE clientes"
}
```

---

### GET /api/history

Lista o historico de consultas em ordem decrescente de data de criacao, com suporte a paginacao.

**Query Parameters:**

| Parametro | Tipo | Padrao | Descricao |
|-----------|------|--------|-----------|
| `page` | `int` | `1` | Numero da pagina (minimo 1) |
| `pageSize` | `int` | `20` | Itens por pagina (entre 1 e 100) |

**Response Headers retornados:**

| Header | Descricao |
|--------|-----------|
| `X-Total-Count` | Total de registros no banco |
| `X-Page` | Numero da pagina atual |
| `X-Page-Size` | Tamanho da pagina atual |

> Os tres headers sao expostos via CORS (`WithExposedHeaders`) para que frontends JavaScript possam le-los apos requisicoes cross-origin.

| Status | Descricao |
|--------|-----------|
| `200 OK` | Array de `QueryResponse` (a pagina solicitada) |

---

### GET /api/history/{id}

Retorna os detalhes completos de um registro de historico identificado pelo GUID.

| Status | Descricao |
|--------|-----------|
| `200 OK` | `QueryResponse` com todos os campos |
| `404 Not Found` | Registro nao encontrado para o ID informado |

---

### DELETE /api/history/{id}

Remove permanentemente um registro de historico. A operacao nao pode ser desfeita.

| Status | Descricao |
|--------|-----------|
| `204 No Content` | Registro excluido com sucesso |
| `404 Not Found` | Registro nao encontrado para o ID informado |

---

### GET /api/export/{id}/pdf

Gera e faz o download de um relatorio PDF formatado em A4 com cabecalho, secoes de pergunta, resposta e SQL gerado, rodape paginado e tempo de execucao. Utiliza QuestPDF com licenca Community.

| Status | Content-Type | Descricao |
|--------|--------------|-----------|
| `200 OK` | `application/pdf` | Arquivo PDF para download |
| `404 Not Found` | `application/json` | Registro nao encontrado |

O nome do arquivo segue o padrao: `consulta-YYYYMMDD-HHmmss.pdf`

---

### GET /api/export/{id}/html

Gera e faz o download de um relatorio HTML completo com estilos CSS embutidos. A resposta em Markdown e convertida para HTML via Markdig.

| Status | Content-Type | Descricao |
|--------|--------------|-----------|
| `200 OK` | `text/html; charset=utf-8` | Arquivo HTML para download |
| `404 Not Found` | `application/json` | Registro nao encontrado |

O nome do arquivo segue o padrao: `consulta-YYYYMMDD-HHmmss.html`

---

### GET /api/export/{id}/markdown

Gera e faz o download do relatorio no formato Markdown puro, ideal para colar em documentacoes ou sistemas como Notion e Obsidian.

| Status | Content-Type | Descricao |
|--------|--------------|-----------|
| `200 OK` | `text/markdown; charset=utf-8` | Arquivo Markdown para download |
| `404 Not Found` | `application/json` | Registro nao encontrado |

O nome do arquivo segue o padrao: `consulta-YYYYMMDD-HHmmss.md`

---

### GET /api/schema

Retorna a representacao textual do schema PostgreSQL publico, incluindo tabelas, colunas, tipos de dados, PKs e FKs. O resultado e mantido em cache por 10 minutos.

**Response:**

```json
{
  "schema": "TABLE clientes (\n  id integer NOT NULL [PK]\n  nome character varying NOT NULL\n  email character varying NULL\n  ativo boolean NOT NULL\n);\n\nTABLE pedidos (\n  id integer NOT NULL [PK]\n  cliente_id integer NOT NULL [FK -> clientes.id]\n  valor_total numeric NOT NULL\n  created_at timestamp NOT NULL\n);\n"
}
```

| Status | Descricao |
|--------|-----------|
| `200 OK` | Objeto `{ schema: string }` com a descricao completa do schema |

---

### POST /api/schema/refresh

Invalida o cache do schema, forcando nova leitura do `information_schema` na proxima chamada.

**Response:**

```json
{
  "mensagem": "Cache de schema invalidado com sucesso."
}
```

| Status | Descricao |
|--------|-----------|
| `200 OK` | Confirmacao da invalidacao |

---

## 💡 Exemplo de Uso com curl

### Executar uma Consulta em Linguagem Natural

```bash
curl -X POST http://localhost:60588/api/query \
  -H "Content-Type: application/json" \
  -d '{"question": "Liste as 10 ultimas vendas do cliente Eduardo Moreira"}'
```

**Response esperada (`200 OK`):**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "question": "Liste as 10 ultimas vendas do cliente Eduardo Moreira",
  "generatedSql": "SELECT v.id, v.data_venda, v.valor_total, v.status FROM vendas v JOIN clientes c ON c.id = v.cliente_id WHERE c.nome ILIKE '%Eduardo Moreira%' ORDER BY v.data_venda DESC LIMIT 10",
  "naturalLanguageResponse": "## Ultimas 10 Vendas de Eduardo Moreira\n\nEncontrei **10 vendas** registradas para o cliente Eduardo Moreira no periodo analisado.\n\n| # | Data | Valor Total | Status |\n|---|------|-------------|--------|\n| 1 | 05/03/2026 | R$ 1.250,00 | Concluida |\n| 2 | 01/03/2026 | R$ 890,00 | Concluida |\n| ... | ... | ... | ... |\n\nO valor total acumulado nas ultimas 10 vendas e de **R$ 9.430,00**.",
  "success": true,
  "errorMessage": null,
  "createdAt": "2026-03-06T18:34:51.000Z",
  "executionTimeMs": 3842
}
```

### Listar o Historico Paginado

```bash
# Pagina 1, 10 itens por pagina
curl "http://localhost:60588/api/history?page=1&pageSize=10" \
  -s -D - | head -20
# Os headers X-Total-Count, X-Page e X-Page-Size aparecem na resposta
```

### Baixar o Relatorio em PDF

```bash
curl -o relatorio.pdf \
  "http://localhost:60588/api/export/3fa85f64-5717-4562-b3fc-2c963f66afa6/pdf"
```

### Verificar o Schema do Banco

```bash
curl http://localhost:60588/api/schema
```

### Forcar Atualizacao do Cache de Schema

```bash
curl -X POST http://localhost:60588/api/schema/refresh
```

---

## 🗄️ Cache de Schema

O schema do banco de dados e a informacao mais custosa de obter — exige multiplos JOINs entre `information_schema.tables`, `information_schema.columns`, `information_schema.table_constraints` e `information_schema.constraint_column_usage`. Por isso, o `DatabaseService` usa `IMemoryCache` para armazenar o resultado por **10 minutos**:

```
Primeira requisicao (cache MISS):
  POST /api/query ──► DatabaseService.GetSchemaAsync()
                           └─► Cache MISS
                                 └─► information_schema (SQL raw + Dapper)
                                       └─► Armazena resultado no cache (TTL 10 min)
                                             └─► Retorna schema string

Requisicoes seguintes (cache HIT, dentro de 10 min):
  POST /api/query ──► DatabaseService.GetSchemaAsync()
                           └─► Cache HIT ──► Retorna schema string (sem tocar no banco)
```

O schema e armazenado com a chave `"db_schema"` e expirado automaticamente pelo `IMemoryCache` apos 10 minutos de inatividade.

### Quando Usar `POST /api/schema/refresh`

Use este endpoint sempre que o schema do banco for alterado e voce precisar que o LLM utilize imediatamente o schema atualizado — sem aguardar o TTL expirar:

- Apos executar migrations de banco de dados (`ALTER TABLE`, `CREATE TABLE`, etc.)
- Apos criar ou renomear tabelas e colunas no banco alvo
- Apos adicionar ou remover indices, chaves estrangeiras ou constraints
- Em automacoes de deploy que alteram a estrutura do banco
- Quando o LLM gerar SQL errado por estar usando um schema desatualizado do cache

---

## 🔧 Variaveis de Configuracao

| Chave (`appsettings.json`) | Descricao | Valor Padrao | Obrigatorio |
|----------------------------|-----------|--------------|-------------|
| `ConnectionStrings:DefaultConnection` | Connection string PostgreSQL no formato Npgsql | — | Sim |
| `Llm:Provider` | Provedor LLM ativo: `Anthropic` ou `Ollama` | `Anthropic` | Nao |
| `Anthropic:ApiKey` | Chave de API da Anthropic (`sk-ant-...`) | — | Sim (se Anthropic) |
| `Anthropic:Model` | Identificador do modelo Claude | `claude-opus-4-6` | Nao |
| `Anthropic:MaxTokens` | Maximo de tokens por resposta do Claude | `4096` | Nao |
| `Ollama:BaseUrl` | URL base do servidor Ollama | `http://localhost:11434` | Sim (se Ollama) |
| `Ollama:Model` | Nome do modelo Ollama (deve estar baixado) | `llama3.2` | Nao |
| `Ollama:MaxTokens` | Maximo de tokens por resposta do Ollama | `4096` | Nao |
| `Cors:AllowedOrigins` | Array de origens CORS permitidas | `["http://localhost:3000"]` | Nao |
| `Logging:LogLevel:Default` | Nivel de log padrao | `Information` | Nao |
| `Logging:LogLevel:Microsoft.AspNetCore` | Nivel de log do framework ASP.NET Core | `Warning` | Nao |

> Todas as chaves podem ser sobrescritas via variaveis de ambiente usando a convencao do ASP.NET Core: substitua `:` por `__` (duplo underscore). Exemplo: `Anthropic:ApiKey` vira `Anthropic__ApiKey`.

### Tabela `query_histories` — Schema de Persistencia

A tabela e criada automaticamente via `EnsureCreated()` na inicializacao da aplicacao. O mapeamento usa convencao snake_case para compatibilidade com PostgreSQL:

| Coluna | Tipo PostgreSQL | Descricao |
|--------|----------------|-----------|
| `id` | `uuid` (PK) | Identificador unico do registro (gerado automaticamente) |
| `question` | `text NOT NULL` | Pergunta original em linguagem natural |
| `generated_sql` | `text NOT NULL` | SQL SELECT gerado pelo LLM |
| `natural_language_response` | `text NOT NULL` | Resposta formatada em Markdown (pt-BR) |
| `raw_results_json` | `text NULL` | Resultado bruto da query em JSON (para re-exportacao) |
| `success` | `boolean NOT NULL` | Indica se o fluxo foi concluido com sucesso |
| `error_message` | `text NULL` | Mensagem de erro quando `success = false` |
| `created_at` | `timestamp with time zone NOT NULL` | Data e hora UTC de criacao |
| `execution_time_ms` | `bigint NOT NULL` | Tempo total de execucao do fluxo em milissegundos |

### Notas Adicionais de Comportamento

- **Limite de linhas**: o `DatabaseService` aplica automaticamente `LIMIT 1000` a toda query executada, independentemente do que o LLM gerar. Isso protege contra volumes excessivos de dados em memoria e no payload.
- **Historico em falha**: mesmo em caso de erro no LLM, na validacao do SQL ou na execucao do banco, o registro de historico e persistido com `Success = false` e a mensagem de erro correspondente. Isso permite auditoria completa de todas as tentativas.
- **Documentacao Scalar**: disponivel apenas em `Development` (`app.Environment.IsDevelopment()`). Em `Production`, o endpoint `/scalar/v1` e o documento `/openapi/v1.json` nao sao expostos.

---

*Documentacao gerada para o projeto LLM to SQL — Backend API. Data: 06/03/2026.*
