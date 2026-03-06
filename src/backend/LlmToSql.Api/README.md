# LLM to SQL API

> API backend em **.NET 10 Minimal API** que converte perguntas em linguagem natural em consultas SQL PostgreSQL, executa as queries com segurança e retorna respostas formatadas em português brasileiro, geradas por um modelo de linguagem grande (LLM).

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet)
![C# 13](https://img.shields.io/badge/C%23-13-239120?style=flat-square&logo=csharp)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-14+-4169E1?style=flat-square&logo=postgresql)
![MediatR](https://img.shields.io/badge/MediatR-12-ff6347?style=flat-square)
![Entity Framework Core](https://img.shields.io/badge/EF_Core-9-purple?style=flat-square)
![FluentValidation](https://img.shields.io/badge/FluentValidation-11-brightgreen?style=flat-square)
![QuestPDF](https://img.shields.io/badge/QuestPDF-2024.10-blue?style=flat-square)

---

## Sumario

1. [Visao Geral da Arquitetura](#1-visao-geral-da-arquitetura)
2. [Tecnologias e Pacotes](#2-tecnologias-e-pacotes)
3. [Provedores de LLM (ILlmService)](#3-provedores-de-llm-illmservice)
4. [Seguranca -- Somente Leitura](#4-seguranca----somente-leitura)
5. [Configuracao e Setup](#5-configuracao-e-setup)
6. [Endpoints da API](#6-endpoints-da-api)
7. [Exemplo de Uso (curl)](#7-exemplo-de-uso-curl)
8. [Cache de Schema](#8-cache-de-schema)
9. [Variaveis de Ambiente](#9-variaveis-de-ambiente)

---

## 1. Visao Geral da Arquitetura

O projeto adota **Clean Architecture** organizada em **Vertical Slices**. Cada funcionalidade (feature) agrupa, em um unico diretorio, o Command/Query MediatR, o Validator FluentValidation, o Handler e o Endpoint Minimal API. Isso elimina a necessidade de navegar por camadas horizontais para entender ou modificar um fluxo completo.

### Estrutura de Pastas

```
LlmToSql.Api/
│
├── Program.cs                          # Composicao root: DI, middleware, roteamento
│
├── Domain/                             # Entidades e tipos de dominio (sem dependencias externas)
│   ├── QueryHistory.cs                 # Entidade persistida via EF Core
│   ├── QueryResponse.cs                # DTO de resposta compartilhado
│   ├── SqlValidationResult.cs          # Value object resultado de validacao SQL
│   └── ExportFormat.cs                 # Enum de formatos de exportacao
│
├── Common/
│   └── Behaviors/
│       └── ValidationBehavior.cs       # Pipeline behavior MediatR + FluentValidation
│
├── Features/                           # Vertical slices por funcionalidade
│   ├── Query/
│   │   ├── ExecuteQuery.cs             # Command + Validator + Handler + SqlValidationException
│   │   └── ExecuteQueryEndpoint.cs     # POST /api/query
│   │
│   ├── History/
│   │   ├── GetHistory.cs               # Query paginada + Handler + PagedResult<T>
│   │   ├── GetHistoryById.cs           # Query por ID + Handler
│   │   ├── DeleteHistory.cs            # Command de exclusao + Handler
│   │   └── HistoryEndpoints.cs         # GET /api/history, GET /api/history/{id}, DELETE /api/history/{id}
│   │
│   ├── Export/
│   │   ├── ExportQuery.cs              # Query de exportacao + Handler + ExportResult
│   │   └── ExportEndpoints.cs          # GET /api/export/{id}/pdf|html|markdown
│   │
│   └── Schema/
│       ├── GetSchema.cs                # Query + Handler (schema com cache)
│       ├── RefreshSchemaCache.cs       # Command + Handler (invalida cache)
│       └── SchemaEndpoints.cs          # GET /api/schema, POST /api/schema/refresh
│
└── Infrastructure/                     # Implementacoes tecnicas (detalhes de infraestrutura)
    ├── Llm/
    │   ├── ILlmService.cs              # Contrato Strategy Pattern para provedores LLM
    │   ├── AnthropicLlmService.cs      # Implementacao via API Anthropic (Claude)
    │   └── OllamaLlmService.cs         # Implementacao via Ollama (modelos locais)
    │
    ├── Persistence/
    │   └── AppDbContext.cs             # DbContext EF Core (tabela query_histories)
    │
    └── Services/
        ├── DatabaseService.cs          # Dapper + Npgsql: schema e execucao read-only
        ├── SqlValidatorService.cs      # Validacao de seguranca do SQL gerado
        └── ExportService.cs            # Geracao de PDF (QuestPDF), HTML e Markdown
```

### Fluxo de uma Requisicao

```
Cliente HTTP
    │
    │  POST /api/query  { "question": "Quantos clientes ativos temos?" }
    ▼
ExecuteQueryEndpoint (Minimal API)
    │  sender.Send(ExecuteQueryCommand)
    ▼
ValidationBehavior (Pipeline MediatR)
    │  FluentValidation: question nao vazia, max 2000 chars
    ▼
ExecuteQueryHandler (IRequestHandler)
    │
    ├─1─► DatabaseService.GetSchemaAsync()
    │       └─► IMemoryCache (cache 10 min) ──► information_schema (PostgreSQL)
    │
    ├─2─► ILlmService.GenerateSqlAsync(question, schema)
    │       └─► AnthropicLlmService ──► POST api.anthropic.com/v1/messages
    │           (ou OllamaLlmService ──► POST localhost:11434/api/chat)
    │
    ├─3─► SqlValidatorService.Validate(sql)
    │       └─► Verifica palavras-chave proibidas + inicio SELECT/WITH
    │
    ├─4─► DatabaseService.ExecuteReadOnlyQueryAsync(sql)
    │       └─► NpgsqlConnection
    │           └─► BEGIN TRANSACTION SERIALIZABLE
    │               SET TRANSACTION READ ONLY
    │               SELECT ... LIMIT 1000
    │               ROLLBACK
    │
    ├─5─► ILlmService.FormatResultsAsync(question, sql, resultsJson, rowCount)
    │       └─► LLM formata resultados em pt-BR (Markdown)
    │
    └─6─► AppDbContext.SaveChangesAsync()
            └─► INSERT INTO query_histories (EF Core + Npgsql)
    │
    ▼
200 OK  QueryResponse { id, question, generatedSql, naturalLanguageResponse, ... }
```

---

## 2. Tecnologias e Pacotes

### Runtime e Framework

| Tecnologia | Versao | Proposito |
|---|---|---|
| .NET | 10 | Runtime e SDK base |
| ASP.NET Core Minimal API | 10 | Definicao de endpoints HTTP sem controllers |
| C# | 13 | Linguagem com primary constructors, records, raw string literals |

### Pacotes NuGet

| Pacote | Versao | Proposito |
|---|---|---|
| `MediatR` | 12.4.1 | Implementacao de CQRS e pipeline behaviors |
| `FluentValidation` | 11.11.0 | Validacao declarativa de comandos e queries |
| `FluentValidation.DependencyInjectionExtensions` | 11.11.0 | Registro automatico de validators via DI |
| `Microsoft.AspNetCore.OpenApi` | 10.0.3 | Geracao nativa de documento OpenAPI 3.x no .NET 10 |
| `Scalar.AspNetCore` | 2.4.4 | UI interativa de documentacao de API (substitui Swagger UI) |
| `Microsoft.EntityFrameworkCore.Design` | 9.0.0 | Scaffolding e migrations EF Core (dev only) |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 9.0.2 | Provider EF Core para PostgreSQL via Npgsql |
| `Npgsql` | 9.0.2 | Driver ADO.NET nativo para PostgreSQL |
| `Dapper` | 2.1.35 | Micro-ORM para consultas de schema via SQL raw |
| `QuestPDF` | 2024.10.4 | Geracao de documentos PDF (licenca Community gratuita) |
| `Markdig` | 0.37.0 | Conversao de Markdown em HTML nos relatorios exportados |

### Detalhamento de Uso por Camada

- **MediatR + ValidationBehavior**: todo comando ou query passa pelo `ValidationBehavior<TRequest, TResponse>` antes de chegar ao handler. Se o FluentValidation encontrar erros, uma `ValidationException` e lancada e interceptada no endpoint, retornando `422 Unprocessable Entity`.

- **EF Core (Npgsql.EF)**: utilizado exclusivamente para persistir e consultar o historico de queries na tabela `query_histories`. A criacao da tabela e feita via `EnsureCreated()` na inicializacao da aplicacao, sem necessidade de migrations.

- **Dapper + Npgsql puro**: utilizado no `DatabaseService` para duas operacoes de baixo nivel: (1) introspeccao do `information_schema` para construir a descricao textual do schema e (2) execucao das queries geradas pelo LLM em transacao somente-leitura.

- **QuestPDF**: gera PDFs A4 com cabecalho, rodape paginado, secoes de pergunta, resposta (Markdown convertido para texto simples) e bloco de codigo SQL com fonte monoespaca.

- **Markdig**: converte a resposta em Markdown gerada pelo LLM para HTML puro, utilizada no relatorio HTML exportado com estilos CSS embutidos.

---

## 3. Provedores de LLM (ILlmService)

### Strategy Pattern

A interface `ILlmService` define o contrato com dois metodos:

```csharp
Task<string> GenerateSqlAsync(string question, string databaseSchema, CancellationToken ct);
Task<string> FormatResultsAsync(string question, string sql, string resultsJson, long rowCount, CancellationToken ct);
```

O `Program.cs` registra a implementacao correta com base na configuracao `Llm:Provider`:

```csharp
var llmProvider = builder.Configuration["Llm:Provider"] ?? "Anthropic";

if (llmProvider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddHttpClient<ILlmService, OllamaLlmService>();
else
    builder.Services.AddHttpClient<ILlmService, AnthropicLlmService>();
```

Nenhum handler ou servico de dominio conhece qual provedor esta ativo. Toda a troca e transparente.

### Comparativo de Provedores

| Caracteristica | AnthropicLlmService | OllamaLlmService |
|---|---|---|
| Provedor | Anthropic (nuvem) | Ollama (local / self-hosted) |
| Endpoint | `https://api.anthropic.com/v1/messages` | `{Ollama:BaseUrl}/api/chat` |
| Autenticacao | Header `x-api-key` + `anthropic-version: 2023-06-01` | Nenhuma (local) |
| Modelo padrao | `claude-opus-4-6` | `llama3.2` |
| Configuracao obrigatoria | `Anthropic:ApiKey` | Servidor Ollama rodando |
| Formato de request | `{ model, max_tokens, system, messages[] }` | `{ model, messages[], stream: false }` |
| Campo da resposta | `content[0].text` | `message.content` |
| Custo | Por token (pago) | Gratuito (hardware local) |
| Qualidade SQL | Alta (Claude Opus) | Depende do modelo baixado |

### Configurando Anthropic (appsettings.json)

```json
{
  "Llm": {
    "Provider": "Anthropic"
  },
  "Anthropic": {
    "ApiKey": "sk-ant-sua-chave-aqui",
    "Model": "claude-opus-4-6",
    "MaxTokens": 4096
  }
}
```

### Configurando Ollama (appsettings.json)

```json
{
  "Llm": {
    "Provider": "Ollama"
  },
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "Model": "llama3.2",
    "MaxTokens": 4096
  }
}
```

Antes de usar o Ollama, baixe o modelo desejado:

```bash
ollama pull llama3.2
```

### Como Adicionar um Novo Provedor

1. Crie uma nova classe em `Infrastructure/Llm/`, por exemplo `GeminiLlmService.cs`, implementando `ILlmService`.
2. Implemente `GenerateSqlAsync` e `FormatResultsAsync` chamando a API do novo provedor.
3. Adicione uma nova secao de configuracao ao `appsettings.json` (ex.: `"Gemini": { "ApiKey": "..." }`).
4. No `Program.cs`, adicione a condicao de registro:

```csharp
else if (llmProvider.Equals("Gemini", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddHttpClient<ILlmService, GeminiLlmService>();
```

5. Configure `"Llm": { "Provider": "Gemini" }` no `appsettings.json`.

Nenhuma outra alteracao e necessaria: os handlers e endpoints continuam funcionando sem modificacao.

---

## 4. Seguranca -- Somente Leitura

A API implementa tres camadas independentes de protecao para garantir que nenhuma operacao de escrita seja executada no banco de dados do usuario.

### Camada 1 -- SqlValidatorService (Validacao Estatica)

O `SqlValidatorService` analisa o SQL gerado pelo LLM antes de qualquer conexao com o banco:

1. **Remove comentarios** SQL de linha (`--`) e de bloco (`/* */`) para evitar ofuscacao de palavras-chave proibidas.
2. **Verifica o inicio da instrucao**: aceita apenas `SELECT` ou `WITH ... SELECT` (CTEs). Qualquer outra instrucao e rejeitada imediatamente.
3. **Verifica palavras-chave proibidas** com expressoes regulares usando `\b` (word boundary) para evitar falsos positivos.

#### Palavras-chave SQL Bloqueadas

| Categoria | Palavras-chave |
|---|---|
| DML (escrita) | `INSERT`, `UPDATE`, `DELETE` |
| DDL (estrutura) | `CREATE`, `ALTER`, `DROP`, `TRUNCATE` |
| DCL (privilegios) | `GRANT`, `REVOKE` |
| Execucao de codigo | `EXECUTE`, `EXEC`, `CALL` |
| Operacoes de sistema | `COPY`, `VACUUM`, `ANALYZE`, `CLUSTER`, `REINDEX`, `RESET`, `LOCK` |

#### Funcoes PostgreSQL Perigosas Bloqueadas

| Funcao | Risco |
|---|---|
| `pg_sleep` | Denial of service por bloqueio |
| `pg_read_file` | Leitura arbitraria do filesystem do servidor |
| `pg_ls_dir` | Listagem de diretorios do servidor |
| `pg_read_binary_file` | Leitura binaria do filesystem |
| `lo_import` | Importacao de arquivos para Large Objects |
| `lo_export` | Exportacao de Large Objects para o filesystem |
| `lo_unlink` | Exclusao de Large Objects |
| `dblink` | Conexao a outros bancos PostgreSQL |
| `pg_execute_server_program` | Execucao de programas no servidor |

### Camada 2 -- Transacao READ ONLY (Protecao em Tempo de Execucao)

Mesmo que um SQL malicioso passe pela validacao estatica, o `DatabaseService` executa toda query dentro de uma transacao PostgreSQL somente-leitura:

```sql
BEGIN TRANSACTION ISOLATION LEVEL SERIALIZABLE;
SET TRANSACTION READ ONLY;
-- query do usuario aqui
ROLLBACK;
```

O PostgreSQL rejeita com erro qualquer tentativa de escrita dentro de uma transacao `READ ONLY`, mesmo que venha de dentro de funcoes ou triggers.

### Camada 3 -- Usuario de Banco Restrito (Permissoes Minimas)

A connection string deve apontar para um usuario PostgreSQL que possui apenas permissao `SELECT` nas tabelas de dados e `SELECT` no `information_schema`. Mesmo que as duas camadas anteriores falhem, o banco rejeitara qualquer operacao de escrita no nivel de autorizacao.

---

## 5. Configuracao e Setup

### Pre-requisitos

| Requisito | Versao Minima | Observacao |
|---|---|---|
| .NET SDK | 10.0 | Download em [dot.net](https://dot.net) |
| PostgreSQL | 14+ | Banco de dados principal |
| Chave Anthropic | -- | Necessaria apenas se `Llm:Provider` = `Anthropic` |
| Ollama | Qualquer | Necessario apenas se `Llm:Provider` = `Ollama` |

### Criando o Usuario Readonly no PostgreSQL

Execute os comandos abaixo conectado como superusuario no PostgreSQL, substituindo `nome_do_banco`, `usuario_readonly` e `senha_segura` pelos valores do seu ambiente:

```sql
-- Cria o usuario somente leitura
CREATE USER usuario_readonly WITH PASSWORD 'senha_segura';

-- Garante conexao ao banco
GRANT CONNECT ON DATABASE nome_do_banco TO usuario_readonly;

-- Garante uso do schema public
GRANT USAGE ON SCHEMA public TO usuario_readonly;

-- Garante SELECT em todas as tabelas existentes
GRANT SELECT ON ALL TABLES IN SCHEMA public TO usuario_readonly;

-- Garante SELECT em tabelas criadas no futuro
ALTER DEFAULT PRIVILEGES IN SCHEMA public
    GRANT SELECT ON TABLES TO usuario_readonly;

-- Opcional: permissao para ler o information_schema (ja e publica no PostgreSQL)
-- Nao e necessaria acao adicional para information_schema
```

> **Atencao**: nunca use um usuario com permissoes de escrita (`INSERT`, `UPDATE`, `DELETE`, `DDL`) na connection string desta API.

### appsettings.json Completo

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=nome_do_banco;Username=usuario_readonly;Password=senha_segura"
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
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:3000",
      "https://meu-frontend.com"
    ]
  }
}
```

### Como Rodar

```bash
# 1. Restaurar dependencias
dotnet restore

# 2. Rodar em modo desenvolvimento (ASPNETCORE_ENVIRONMENT=Development)
dotnet run

# 3. Rodar apontando para um appsettings especifico
dotnet run --environment Staging
```

A API estara disponivel em:

- HTTPS: `https://localhost:60587`
- HTTP: `http://localhost:60588`

### Documentacao Interativa (Scalar)

Em modo `Development`, a documentacao interativa fica disponivel em:

```
https://localhost:60587/scalar/v1
```

O documento OpenAPI bruto (JSON) fica em:

```
https://localhost:60587/openapi/v1.json
```

> A UI do Scalar e uma alternativa moderna ao Swagger UI, com suporte a temas, autenticacao integrada e melhor experiencia de uso.

---

## 6. Endpoints da API

Todos os endpoints retornam JSON no padrao RFC 7807 (Problem Details) em caso de erro.

### Consultas

| Metodo | Rota | Descricao | Body | Responses |
|---|---|---|---|---|
| `POST` | `/api/query` | Executa uma pergunta em linguagem natural | `{ "question": "string" }` | `200 OK`, `422 Unprocessable Entity`, `500 Internal Server Error` |

**Body da requisicao** (`POST /api/query`):

```json
{
  "question": "Quais os 10 clientes com maior valor total de pedidos?"
}
```

**Restricoes de validacao**:
- `question`: obrigatorio, maximo de 2000 caracteres.

**Response de sucesso** (`200 OK`):

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "question": "Quais os 10 clientes com maior valor total de pedidos?",
  "generatedSql": "SELECT c.nome, SUM(p.valor_total) AS total_pedidos FROM clientes c JOIN pedidos p ON c.id = p.cliente_id GROUP BY c.id, c.nome ORDER BY total_pedidos DESC LIMIT 10",
  "naturalLanguageResponse": "## Os 10 maiores clientes por volume de pedidos\n\nEncontrei **10 clientes** com os maiores valores acumulados...",
  "success": true,
  "errorMessage": null,
  "createdAt": "2026-03-06T14:30:00Z",
  "executionTimeMs": 2340
}
```

**Response de erro de validacao** (`422`):

```json
{
  "erros": {
    "Question": ["A pergunta nao pode ser vazia."]
  }
}
```

**Response de SQL invalido** (`422`):

```json
{
  "erro": "Operacao nao permitida detectada: 'DROP'.",
  "sqlGerado": "DROP TABLE clientes"
}
```

---

### Historico

| Metodo | Rota | Descricao | Params | Responses |
|---|---|---|---|---|
| `GET` | `/api/history` | Lista o historico paginado | `?page=1&pageSize=20` | `200 OK` |
| `GET` | `/api/history/{id}` | Obtem um registro pelo ID | `id` (GUID na rota) | `200 OK`, `404 Not Found` |
| `DELETE` | `/api/history/{id}` | Exclui um registro | `id` (GUID na rota) | `204 No Content`, `404 Not Found` |

**Headers de paginacao retornados** pelo `GET /api/history`:

| Header | Descricao |
|---|---|
| `X-Total-Count` | Total de registros no banco |
| `X-Page` | Numero da pagina atual |
| `X-Page-Size` | Tamanho da pagina atual |

Os headers `X-Total-Count`, `X-Page` e `X-Page-Size` sao expostos via CORS (`WithExposedHeaders`) para que frontends possam le-los.

**Exemplo de response** (`GET /api/history`):

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "question": "Quais os 10 clientes com maior valor total de pedidos?",
    "generatedSql": "SELECT ...",
    "naturalLanguageResponse": "## Os 10 maiores clientes...",
    "success": true,
    "errorMessage": null,
    "createdAt": "2026-03-06T14:30:00Z",
    "executionTimeMs": 2340
  }
]
```

---

### Exportacao

| Metodo | Rota | Descricao | Params | Content-Type do Response |
|---|---|---|---|---|
| `GET` | `/api/export/{id}/pdf` | Exporta relatorio em PDF | `id` (GUID na rota) | `application/pdf` |
| `GET` | `/api/export/{id}/html` | Exporta relatorio em HTML | `id` (GUID na rota) | `text/html; charset=utf-8` |
| `GET` | `/api/export/{id}/markdown` | Exporta relatorio em Markdown | `id` (GUID na rota) | `text/markdown; charset=utf-8` |

Todos os endpoints de exportacao retornam `200 OK` com o arquivo para download ou `404 Not Found` se o ID nao existir. O nome do arquivo no header `Content-Disposition` segue o padrao `consulta-YYYYMMDD-HHmmss.{ext}`.

**Conteudo do relatorio gerado**:

- **Pergunta original** do usuario
- **Resposta em linguagem natural** gerada pelo LLM
- **SQL gerado** com formatacao de codigo
- **Metadados**: ID do registro, data/hora, tempo de execucao em ms

---

### Schema

| Metodo | Rota | Descricao | Body | Responses |
|---|---|---|---|---|
| `GET` | `/api/schema` | Retorna o schema do banco de dados | -- | `200 OK` |
| `POST` | `/api/schema/refresh` | Invalida o cache do schema | -- | `200 OK` |

**Response** (`GET /api/schema`):

```json
{
  "schema": "TABLE clientes (\n  id integer NOT NULL [PK]\n  nome character varying NOT NULL\n  email character varying NULL\n  ativo boolean NOT NULL\n);\n\nTABLE pedidos (\n  id integer NOT NULL [PK]\n  cliente_id integer NOT NULL [FK -> clientes.id]\n  valor_total numeric NOT NULL\n  created_at timestamp NOT NULL\n);\n"
}
```

**Response** (`POST /api/schema/refresh`):

```json
{
  "mensagem": "Cache de schema invalidado com sucesso."
}
```

---

## 7. Exemplo de Uso (curl)

### Executar uma consulta em linguagem natural

```bash
curl -X POST https://localhost:60587/api/query \
  -H "Content-Type: application/json" \
  -k \
  -d '{
    "question": "Quais os 5 produtos mais vendidos no ultimo mes?"
  }'
```

**Response esperada:**

```json
{
  "id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "question": "Quais os 5 produtos mais vendidos no ultimo mes?",
  "generatedSql": "SELECT p.nome AS produto, SUM(ip.quantidade) AS total_vendido FROM produtos p JOIN itens_pedido ip ON p.id = ip.produto_id JOIN pedidos pd ON ip.pedido_id = pd.id WHERE pd.created_at >= NOW() - INTERVAL '1 month' GROUP BY p.id, p.nome ORDER BY total_vendido DESC LIMIT 5",
  "naturalLanguageResponse": "## Os 5 produtos mais vendidos no ultimo mes\n\nAnalisando os pedidos do ultimo mes, encontrei os seguintes produtos com maior volume de vendas:\n\n| Produto | Unidades Vendidas |\n|---|---|\n| Produto A | 342 |\n| Produto B | 287 |\n| Produto C | 201 |\n| Produto D | 156 |\n| Produto E | 98 |\n\nO **Produto A** lidera com **342 unidades**, representando aproximadamente **30%** do total de vendas do periodo.",
  "success": true,
  "errorMessage": null,
  "createdAt": "2026-03-06T14:35:00Z",
  "executionTimeMs": 3120
}
```

### Listar historico (segunda pagina, 10 itens por pagina)

```bash
curl -s "https://localhost:60587/api/history?page=2&pageSize=10" \
  -H "Accept: application/json" \
  -k \
  -D - | head -20
```

### Exportar relatorio em PDF

```bash
curl -o relatorio.pdf \
  "https://localhost:60587/api/export/a1b2c3d4-e5f6-7890-abcd-ef1234567890/pdf" \
  -k
```

### Invalidar cache do schema apos migracoes de banco

```bash
curl -X POST "https://localhost:60587/api/schema/refresh" -k
```

---

## 8. Cache de Schema

O schema do banco de dados e uma informacao relativamente estatica e cara de obter (requer multiplos JOINs no `information_schema`). Por isso, o `DatabaseService` utiliza `IMemoryCache` para armazenar a descricao textual do schema por **10 minutos**.

```
Primeira requisicao:
  GET /api/query ──► DatabaseService.GetSchemaAsync()
                       └─► Cache MISS ──► information_schema (SQL + Dapper)
                                          └─► Armazena no cache por 10 min
                                              Retorna schema string

Requisicoes seguintes (dentro de 10 min):
  GET /api/query ──► DatabaseService.GetSchemaAsync()
                       └─► Cache HIT ──► Retorna schema string (sem tocar no banco)
```

### Quando usar `POST /api/schema/refresh`

Use o endpoint de refresh sempre que o schema do banco for alterado e voce precisar que o LLM tenha conhecimento imediato das mudancas:

- Apos executar migrations de banco de dados
- Apos criar ou renomear tabelas e colunas
- Apos adicionar ou remover chaves estrangeiras
- Em ambientes de desenvolvimento com mudancas frequentes de schema

Sem o refresh, o LLM continuara gerando SQL baseado no schema antigo (em cache) ate o TTL de 10 minutos expirar naturalmente.

---

## 9. Variaveis de Ambiente

Todas as configuracoes podem ser sobrescritas via variaveis de ambiente usando a convencao de nomes do ASP.NET Core (`:` e substituido por `__` ou pela notacao hierarquica com `:`).

| Chave (appsettings) | Variavel de Ambiente | Descricao | Valor Padrao |
|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | Connection string do PostgreSQL | *(obrigatorio)* |
| `Llm:Provider` | `Llm__Provider` | Provedor LLM ativo: `Anthropic` ou `Ollama` | `Anthropic` |
| `Anthropic:ApiKey` | `Anthropic__ApiKey` | Chave de API da Anthropic | *(obrigatorio se Anthropic)* |
| `Anthropic:Model` | `Anthropic__Model` | Modelo Claude a usar | `claude-opus-4-6` |
| `Anthropic:MaxTokens` | `Anthropic__MaxTokens` | Limite de tokens por resposta | `4096` |
| `Ollama:BaseUrl` | `Ollama__BaseUrl` | URL base do servidor Ollama | `http://localhost:11434` |
| `Ollama:Model` | `Ollama__Model` | Modelo Ollama a usar | `llama3.2` |
| `Ollama:MaxTokens` | `Ollama__MaxTokens` | Limite de tokens por resposta (Ollama) | `4096` |
| `Cors:AllowedOrigins` | `Cors__AllowedOrigins__0` | Origins permitidas pelo CORS | `http://localhost:3000` |
| `Logging:LogLevel:Default` | `Logging__LogLevel__Default` | Nivel de log padrao | `Information` |
| `Logging:LogLevel:Microsoft.AspNetCore` | `Logging__LogLevel__Microsoft.AspNetCore` | Nivel de log do framework | `Warning` |
| `ASPNETCORE_ENVIRONMENT` | `ASPNETCORE_ENVIRONMENT` | Ambiente da aplicacao | `Production` |
| `ASPNETCORE_URLS` | `ASPNETCORE_URLS` | URLs de escuta (substitui launchSettings) | `https://+:60587` |

### Exemplo com variaveis de ambiente (Docker / CI)

```bash
export ConnectionStrings__DefaultConnection="Host=db;Port=5432;Database=producao;Username=readonly;Password=s3cr3t"
export Llm__Provider="Anthropic"
export Anthropic__ApiKey="sk-ant-prod-key-aqui"
export Anthropic__Model="claude-opus-4-6"
export Cors__AllowedOrigins__0="https://app.meudominio.com"
export ASPNETCORE_ENVIRONMENT="Production"

dotnet LlmToSql.Api.dll
```

---

## Observacoes Adicionais

### Tabela de Historico (query_histories)

A tabela e criada automaticamente via `EnsureCreated()` na inicializacao da aplicacao. O mapeamento usa convencao snake_case para compatibilidade com PostgreSQL:

| Coluna | Tipo PostgreSQL | Descricao |
|---|---|---|
| `id` | `uuid` (PK) | Identificador unico do registro |
| `question` | `text NOT NULL` | Pergunta original do usuario |
| `generated_sql` | `text` | SQL SELECT gerado pelo LLM |
| `natural_language_response` | `text` | Resposta formatada em pt-BR |
| `raw_results_json` | `text NULL` | Resultado bruto da query em JSON |
| `success` | `boolean` | Indica se a consulta foi bem-sucedida |
| `error_message` | `text NULL` | Mensagem de erro (quando success = false) |
| `created_at` | `timestamp` | Data e hora UTC de criacao |
| `execution_time_ms` | `bigint` | Tempo total de execucao em milissegundos |

### Limite de Linhas

O `DatabaseService` aplica automaticamente `LIMIT 1000` a toda query executada, independentemente do que o LLM gerar. Isso protege contra queries que retornariam volumes excessivos de dados, tanto em memoria quanto no payload da resposta.

### CORS

Os headers expostos ao frontend via CORS sao:
- `X-Total-Count`
- `X-Page`
- `X-Page-Size`

Configure as origins permitidas em `Cors:AllowedOrigins` no `appsettings.json` ou via variavel de ambiente.
