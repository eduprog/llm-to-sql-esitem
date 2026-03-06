# LLM to SQL

Consulte seu banco de dados PostgreSQL em linguagem natural. A IA interpreta sua pergunta, gera o SQL, executa com acesso **somente leitura** e apresenta os resultados em português.

## Estrutura

```
src/
├── backend/
│   └── LlmToSql.Api/         # .NET 10 Web API
└── frontend/
    └── llm-chat/             # Nuxt 3 + Nuxt UI
```

## Funcionalidades

- Chat em linguagem natural para consultar dados
- Geração de SQL via Claude (Anthropic)
- Validação de somente leitura (SELECT) — dupla camada: validação textual + transação read-only
- Schema do banco descoberto automaticamente via `information_schema`
- Histórico de consultas persistido no PostgreSQL
- Exportação de respostas em **PDF**, **HTML** e **Markdown**
- Visualização do SQL gerado (expansível no chat)
- Cache de schema (10 minutos) para performance

---

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/)
- PostgreSQL 14+
- Chave de API da [Anthropic](https://console.anthropic.com/)

---

## Configuração

### 1. Usuário de banco somente leitura (recomendado)

```sql
-- Crie um usuário somente leitura no PostgreSQL
CREATE USER llm_readonly WITH PASSWORD 'senha_segura';
GRANT CONNECT ON DATABASE seu_banco TO llm_readonly;
GRANT USAGE ON SCHEMA public TO llm_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA public TO llm_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT ON TABLES TO llm_readonly;
```

### 2. Backend

Edite `src/backend/LlmToSql.Api/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=seu_banco;Username=llm_readonly;Password=senha_segura"
  },
  "Anthropic": {
    "ApiKey": "sk-ant-...",
    "Model": "claude-opus-4-6",
    "MaxTokens": 4096
  }
}
```

> A tabela `query_histories` é criada automaticamente na primeira execução.

### 3. Frontend

Crie `src/frontend/llm-chat/.env` com base no `.env.example`:

```env
NUXT_PUBLIC_API_BASE=http://localhost:5000
```

---

## Rodando

### Backend

```bash
cd src/backend/LlmToSql.Api
dotnet restore
dotnet run
# API disponível em http://localhost:5000
# Swagger em http://localhost:5000/swagger
```

### Frontend

```bash
cd src/frontend/llm-chat
npm install
npm run dev
# Frontend em http://localhost:3000
```

---

## Endpoints da API

| Método | Rota | Descrição |
|--------|------|-----------|
| `POST` | `/api/query` | Executa consulta em linguagem natural |
| `GET` | `/api/history` | Lista histórico (paginado) |
| `GET` | `/api/history/{id}` | Detalhe de uma consulta |
| `DELETE` | `/api/history/{id}` | Remove do histórico |
| `GET` | `/api/export/{id}/pdf` | Exporta como PDF |
| `GET` | `/api/export/{id}/html` | Exporta como HTML |
| `GET` | `/api/export/{id}/markdown` | Exporta como Markdown |
| `GET` | `/api/schema` | Exibe schema descoberto |
| `POST` | `/api/schema/refresh` | Invalida cache de schema |

---

## Segurança — Somente Leitura

A aplicação usa duas camadas de proteção:

1. **Validação textual** (`SqlValidatorService`): analisa o SQL gerado e bloqueia qualquer operação que não seja `SELECT` ou `WITH...SELECT`. Também bloqueia funções PostgreSQL perigosas como `pg_read_file`, `lo_import`, etc.

2. **Transação read-only** (`DatabaseService`): toda consulta é executada dentro de uma transação com `SET TRANSACTION READ ONLY`, garantindo que mesmo um SQL malicioso não consiga modificar dados.

3. **Usuário de banco restrito**: recomenda-se conectar com um usuário PostgreSQL que só tem permissão `SELECT`.

---

## Pacotes principais

### Backend
- `Npgsql` + `Dapper` — acesso ao PostgreSQL
- `Npgsql.EntityFrameworkCore.PostgreSQL` — histórico com EF Core
- `QuestPDF` — geração de PDF
- `Markdig` — conversão Markdown → HTML

### Frontend
- `Nuxt 3` + `@nuxt/ui` — interface
- `marked` — renderização de Markdown no chat
