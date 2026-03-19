# Frontend — Documentação Técnica

## Visão Geral

Interface web do sistema **LLM to SQL**, que permite ao usuário fazer perguntas em linguagem natural, receber respostas geradas via IA e baixar os resultados em PDF, HTML ou Markdown.

**Stack:**
- Nuxt 3.21 · Vue 3.5 · Nitro 2.13 · Vite 7.3
- @nuxt/ui v3 (Tailwind CSS v4 + Reka UI headless)
- marked v15 (renderização de Markdown)
- TypeScript 5.7

---

## Estrutura de Arquivos

```
src/frontend/llm-chat/
├── app.vue                      # Root: <UApp> wraps <NuxtPage>
├── pages/
│   └── index.vue                # Única página — layout ChatGPT
├── components/
│   ├── ChatMessage.vue          # Mensagem individual (user/loading/error/assistant)
│   ├── ChatInput.vue            # Textarea + chips de sugestão + botão enviar
│   └── ChatHistory.vue          # Sidebar com histórico paginado da API
├── composables/
│   └── useChat.ts               # Lógica central: sendMessage, downloadExport, clearHistory
├── types/
│   └── index.ts                 # Interfaces TypeScript: QueryResponse, ChatMessage, ExportFormat
├── assets/css/
│   └── main.css                 # @plugin "@tailwindcss/typography" (ativa classes prose)
├── nuxt.config.ts               # Configuração Nuxt: proxy, runtimeConfig, módulos
└── package.json
```

---

## Integração com o Backend

### Proxy de Desenvolvimento (Nitro devProxy)

Em desenvolvimento, o Nitro faz proxy reverso de todas as requisições `/api/*` para o backend .NET:

```typescript
// nuxt.config.ts
nitro: {
  devProxy: {
    '/api': {
      target: 'http://localhost:60588/api',
      changeOrigin: true
    }
  }
}
```

**Mapeamento de rotas:**
| Requisição Frontend | Backend (.NET) |
|---|---|
| `POST /api/query` | `POST http://localhost:60588/api/query` |
| `GET /api/history?pageSize=30` | `GET http://localhost:60588/api/history?pageSize=30` |
| `GET /api/export/{id}/pdf` | `GET http://localhost:60588/api/export/{id}/pdf` |
| `GET /api/schema` | `GET http://localhost:60588/api/schema` |

> Porta `60588` definida em `src/backend/LlmToSql.Api/Properties/launchSettings.json`.
> CORS do backend permite `http://localhost:3000` (porta padrão do Nuxt).

### Em Produção

Configure a variável de ambiente `NUXT_PUBLIC_API_BASE` com a URL base do backend:

```bash
NUXT_PUBLIC_API_BASE=https://api.meudominio.com
```

O `apiBase` é lido via `useRuntimeConfig().public.apiBase` no composable e no ChatHistory.

---

## Fluxo de Dados

### Envio de Pergunta (`sendMessage`)

```
Usuário digita pergunta
    → useChat.sendMessage(question)
        → messages.push(userMsg)               # bolha azul direita
        → messages.push(assistantMsg{loading}) # skeleton esquerda
        → $fetch POST /api/query {question}    # timeout 10min (Ollama pode demorar)
            ↓ sucesso
            → assistantMsg.content = naturalLanguageResponse
            → assistantMsg.queryResponse = response
            → assistantMsg.loading = false
            ↓ erro
            → assistantMsg.role = 'error'
            → assistantMsg.content = detail|message|error
        → historyRef.refresh()                 # atualiza sidebar
        → scrollIntoView(chatEndRef)           # rola para última mensagem
```

### Download de Exportação (`downloadExport`)

```
Usuário clica no dropdown Exportar → PDF/HTML/Markdown
    → useChat.downloadExport(queryId, format)
        → fetch GET /api/export/{id}/{format}
        → blob → URL.createObjectURL
        → <a download> → click programático → remove da DOM
        → URL.revokeObjectURL (libera memória)
    → toast.add (success | error)
```

---

## Componentes

### `ChatMessage.vue`

Renderiza uma mensagem no chat com 4 estados distintos:

| Estado | Condição | Visual |
|---|---|---|
| `user` | `message.role === 'user'` | Bolha azul alinhada à direita |
| `loading` | `message.loading === true` | Skeleton + spinner "Gerando resposta..." |
| `error` | `message.role === 'error'` | `<UAlert color="error">` com texto do backend |
| `assistant` | default (role === 'assistant') | Card branco com markdown, botão Ver SQL e dropdown Exportar |

**Markdown rendering:**
```typescript
// marked.parseSync() garante retorno síncrono (v15 typed as string | Promise<string>)
const renderedContent = computed(() =>
  props.message.content ? marked.parseSync(props.message.content) : ''
)
```

**SQL expansível:**
- Toggle `sqlVisible` mostra/oculta o bloco `<pre>` com o SQL gerado
- Botão "Copiar" usa `navigator.clipboard.writeText()` com feedback visual de 2s

**Exportação (Nuxt UI v3 DropdownMenu API):**
```typescript
// Array de arrays — cada grupo separado por divisor visual no dropdown
const exportItems = computed(() => [
  [
    { label: 'Baixar PDF',      icon: '...', onSelect: () => handleDownload('pdf') },
    { label: 'Baixar HTML',     icon: '...', onSelect: () => handleDownload('html') },
    { label: 'Baixar Markdown', icon: '...', onSelect: () => handleDownload('markdown') }
  ]
])
```

### `ChatInput.vue`

- `<UTextarea autoresize :rows="1" :maxrows="6">` — redimensiona conforme texto
- `Enter` envia; `Shift+Enter` insere quebra de linha
- Chips de sugestão visíveis quando o campo está vazio e não está carregando
- Desabilitado durante `loading`

### `ChatHistory.vue`

- `useFetch` **sem `await`** e com `lazy: true` — executa apenas no cliente
- `defineExpose({ refresh })` — permite que `index.vue` chame `historyRef.value?.refresh()` após nova mensagem
- Skeletons de loading (`USkeleton`) e estado vazio
- Click em item re-submete a pergunta via `emit('select', item.question)`

---

## Composable `useChat`

```typescript
// Estado reativo
messages: ReadonlyRef<ChatMessage[]>
loading:  ReadonlyRef<boolean>
error:    ReadonlyRef<string | null>

// Métodos
sendMessage(question: string):              Promise<void>
downloadExport(queryId: string, format):    Promise<void>
clearHistory():                             void
```

O composable é instanciado uma vez em `index.vue`. O estado é local (não compartilhado globalmente via `useState`), o que é suficiente para a arquitetura de página única.

---

## Tipos TypeScript

```typescript
// types/index.ts — espelha os DTOs do backend (.NET)
interface QueryResponse {
  id: string                        // Guid → UUID string
  question: string
  generatedSql: string
  naturalLanguageResponse: string   // Markdown
  success: boolean
  errorMessage?: string
  createdAt: string                 // ISO 8601 UTC
  executionTimeMs: number
}

interface ChatMessage {
  id: string                        // UUID local (crypto.randomUUID)
  role: 'user' | 'assistant' | 'error'
  content: string
  queryResponse?: QueryResponse     // Presente somente em mensagens do assistente
  timestamp: Date
  loading?: boolean                 // Skeleton state enquanto aguarda resposta
}

type ExportFormat = 'pdf' | 'html' | 'markdown'
```

---

## Correções Aplicadas

### 1. `await useFetch` em componente não-page

**Problema:** `await useFetch(...)` em `ChatHistory.vue` exigia que o componente pai
fosse assíncrono ou tivesse um wrapper `<Suspense>`. Sem isso, o componente não
renderizava nada durante SSR e causava erros de hidratação.

**Solução:**
```diff
- const { data: history, refresh, pending } = await useFetch<HistoryItem[]>(
-   `${apiBase}/api/history?pageSize=30`,
-   { default: () => [] }
- )
+ // lazy: true — executa apenas no cliente; sem await para não exigir <Suspense> no pai
+ const { data: history, refresh, pending } = useFetch<HistoryItem[]>(
+   `${apiBase}/api/history?pageSize=30`,
+   { default: () => [], lazy: true }
+ )
```

**Por quê `lazy: true`:** A sidebar de histórico não é crítica para o primeiro render.
Evitar SSR elimina round-trip desnecessário ao backend durante a hidratação.

### 2. `marked.parse()` retorno ambíguo no v15

**Problema:** No marked v15, `marked.parse()` é tipado como `string | Promise<string>`.
O cast `as string` suprimia o erro TypeScript mas era semanticamente frágil.

**Solução:**
```diff
- props.message.content ? (marked.parse(props.message.content) as string) : ''
+ props.message.content ? marked.parseSync(props.message.content) : ''
```

`marked.parseSync()` é garantidamente síncrono e retorna `string` diretamente,
sem necessidade de cast.

---

## Scripts Disponíveis

```bash
npm run dev        # Servidor de desenvolvimento (http://localhost:3000)
npm run build      # Build de produção (output em .output/)
npm run preview    # Preview do build de produção
npm run generate   # SSG (geração estática)
```

### Pré-requisitos para Desenvolvimento

1. Backend .NET rodando em `http://localhost:60588`
2. PostgreSQL acessível pela connection string do backend

### Build de Produção

```bash
cd src/frontend/llm-chat
npm install
npm run build
node .output/server/index.mjs   # ou configure NUXT_PUBLIC_API_BASE para produção
```

---

## Avisos Não-Críticos do Build

| Warning | Causa | Impacto |
|---|---|---|
| `Sourcemap is likely to be incorrect` | Plugin `@tailwindcss/vite` não emite sourcemaps no build SSR | Nenhum em produção; apenas dificulta debug de CSS |
| `DEP0155` trailing slash in exports | `@iconify/utils`, `@vueuse/core` (libs de terceiros) | Nenhum — Node.js ainda suporta, apenas deprecation warning |

Ambos são limitações de bibliotecas de terceiros, não do código do projeto.
