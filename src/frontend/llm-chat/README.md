# LLM to SQL — Frontend

> Interface de chat em linguagem natural para consultas inteligentes a banco de dados via IA.

![Nuxt 3](https://img.shields.io/badge/Nuxt-3.x-00DC82?style=flat&logo=nuxt.js&logoColor=white)
![Vue 3](https://img.shields.io/badge/Vue-3.x-4FC08D?style=flat&logo=vue.js&logoColor=white)
![Nuxt UI](https://img.shields.io/badge/Nuxt_UI-3.x-00DC82?style=flat&logo=nuxt.js&logoColor=white)
![TypeScript](https://img.shields.io/badge/TypeScript-5.x-3178C6?style=flat&logo=typescript&logoColor=white)
![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-3.x-06B6D4?style=flat&logo=tailwindcss&logoColor=white)

---

## Sumario

1. [Descricao](#1-descricao)
2. [Funcionalidades](#2-funcionalidades)
3. [Tecnologias e Dependencias](#3-tecnologias-e-dependencias)
4. [Estrutura de Arquivos](#4-estrutura-de-arquivos)
5. [Composable useChat](#5-composable-usechat)
6. [Tipos TypeScript](#6-tipos-typescript)
7. [Configuracao e Setup](#7-configuracao-e-setup)
8. [Integracao com o Backend](#8-integracao-com-o-backend)
9. [Componentes — Guia de Uso](#9-componentes--guia-de-uso)
10. [Personalizacao](#10-personalizacao)

---

## 1. Descricao

O **LLM to SQL Frontend** e a camada de interface do sistema de consulta inteligente a banco de dados. O usuario digita perguntas em **linguagem natural** (portugues, ingles ou qualquer idioma) e a aplicacao envia essas perguntas para a API .NET no backend, que usa um modelo de linguagem (LLM) para gerar a consulta SQL equivalente, executa a consulta e retorna uma resposta tambem em linguagem natural.

O frontend e um **cliente puro**: nao possui logica de negocio propria. Toda a inteligencia reside no backend .NET. A interface foi construida com foco em:

- **Usabilidade**: layout familiar de chat, sem curva de aprendizado.
- **Transparencia**: o usuario pode inspecionar o SQL gerado pela IA a qualquer momento.
- **Seguranca visual**: badges e avisos deixam claro que as consultas sao somente leitura.
- **Exportacao**: respostas podem ser baixadas nos formatos PDF, HTML e Markdown.

---

## 2. Funcionalidades

### Chat em linguagem natural

O usuario escreve perguntas em texto livre na area de input. O sistema envia a pergunta para o backend, que processa e retorna a resposta. O historico de mensagens da sessao atual fica visivel na area principal do chat.

### Renderizacao de respostas em Markdown

As respostas do assistente (vindas do backend) sao renderizadas como HTML atraves da biblioteca `marked`. Isso permite que o backend retorne tabelas, listas, titulos e formatacao rica, que sao exibidos visualmente na interface.

### Visualizacao expansivel do SQL gerado

Cada resposta do assistente exibe um botao **"Ver SQL"**. Ao clicar, um bloco de codigo com o SQL gerado pela IA aparece com animacao `slide-down`. O bloco tem syntax highlighting em verde sobre fundo escuro e um botao de **copia para area de transferencia**.

### Historico de consultas na sidebar

A barra lateral esquerda exibe as ultimas 30 consultas realizadas (carregadas da API). Cada item mostra o texto da pergunta, a data e o tempo de execucao em milissegundos. Consultas que falharam exibem um icone de aviso em vermelho. Clicar em um item da sidebar reenvia aquela pergunta ao chat. Ha um botao de **refresh manual** no topo da sidebar.

### Sugestoes de perguntas de exemplo

Quando o campo de input esta vazio e nao ha carregamento em andamento, chips clicaveis com exemplos de perguntas aparecem acima da area de texto. Ao clicar em um chip, a pergunta e preenchida automaticamente no campo de texto. Na tela inicial (sem mensagens), cards clicaveis com tres exemplos tambem servem como ponto de partida.

### Download de respostas em PDF, HTML e Markdown

Cada resposta do assistente oferece um dropdown **"Exportar"** com tres opcoes: PDF, HTML e Markdown. Ao selecionar, o frontend chama o backend que gera o arquivo e o retorna como blob. O download e iniciado automaticamente pelo navegador. Um toast de confirmacao e exibido apos o download bem-sucedido.

### Dark mode e Light mode

A aplicacao suporta alternancia entre tema claro e escuro via o componente `UColorModeButton` do Nuxt UI, posicionado no header. O estado do tema e persistido automaticamente pelo Nuxt UI.

### Animacoes de transicao

- **Sidebar**: abre e fecha com transicao de largura (0 a 18rem) e opacidade, durando 0.25s.
- **Bloco SQL expandivel**: expande e recolhe com transicao de `max-height` e opacidade, durando 0.2s.

### Loading skeleton enquanto aguarda resposta

Enquanto a API processa a consulta, um skeleton com quatro linhas de larguras variadas aparece no lugar da mensagem do assistente, junto com o texto "Analisando e gerando resposta...". Isso indica visualmente ao usuario que o sistema esta trabalhando.

### Botao para limpar o chat

Quando ha mensagens na sessao atual, um botao **"Limpar chat"** aparece no header. Ele limpa o historico de mensagens da sessao sem afetar o historico persistido no backend.

### Abertura e fechamento da sidebar

Um botao no header alterna a visibilidade da sidebar com icone contextual: `sidebar` quando aberta, `bars-3` quando fechada.

---

## 3. Tecnologias e Dependencias

### Dependencias de producao

| Pacote | Versao | Finalidade |
|---|---|---|
| `nuxt` | `^3.15.0` | Framework principal. Fornece SSR/SPA, file-based routing, auto-imports e ecossistema de modulos. |
| `@nuxt/ui` | `^3.0.0` | Biblioteca de componentes UI baseada em Tailwind CSS e Headless UI. Fornece `UButton`, `UCard`, `UTextarea`, `USkeleton`, `UAlert`, `UDropdownMenu`, `UBadge`, `UColorModeButton`, `UIcon` e o sistema de toast. |
| `vue` | `^3.5.0` | Framework reativo subjacente. Usado com Composition API e `<script setup>`. |
| `marked` | `^15.0.0` | Parser de Markdown para HTML. Converte as respostas em linguagem natural vindas do backend em HTML renderizavel. |

### Dependencias de desenvolvimento

| Pacote | Versao | Finalidade |
|---|---|---|
| `typescript` | `^5.7.0` | Superset tipado do JavaScript. Garante type safety em todo o codigo da aplicacao. |
| `@nuxt/devtools` | `latest` | Painel de inspeção e debug integrado ao navegador durante o desenvolvimento. |

### Tecnologias implicitas (gerenciadas pelo Nuxt/Nuxt UI)

| Tecnologia | Finalidade |
|---|---|
| **Tailwind CSS** | Estilizacao utility-first, gerenciada automaticamente pelo modulo `@nuxt/ui`. |
| **Vite** | Bundler e servidor de desenvolvimento, interno ao Nuxt 3. |
| **Nitro** | Motor de servidor do Nuxt, responsavel pelo SSR e pela build de producao. |

---

## 4. Estrutura de Arquivos

```
src/frontend/llm-chat/
|
+-- pages/
|   +-- index.vue          <- Pagina principal. Orquestra todo o layout: sidebar,
|                             header, area de mensagens e input. Gerencia o estado
|                             de abertura da sidebar, o scroll automatico e os
|                             eventos de download e envio de mensagens.
|
+-- components/
|   +-- ChatMessage.vue    <- Componente de renderizacao de uma unica mensagem.
|   |                         Trata quatro estados: mensagem do usuario, loading
|   |                         skeleton, mensagem de erro e resposta do assistente
|   |                         (com Markdown, SQL expansivel e dropdown de exportacao).
|   |
|   +-- ChatInput.vue      <- Area de composicao de mensagem. Contem o textarea
|   |                         auto-expansivo, os chips de sugestao e o botao de envio.
|   |                         Trata Enter (enviar) e Shift+Enter (nova linha).
|   |
|   +-- ChatHistory.vue    <- Sidebar de historico. Busca as ultimas 30 consultas
|                             da API via useFetch, exibe skeletons durante o
|                             carregamento e expoe o metodo refresh() para o
|                             componente pai via defineExpose.
|
+-- composables/
|   +-- useChat.ts         <- Composable central. Gerencia o estado reativo das
|                             mensagens da sessao, o estado de loading/error, e
|                             implementa sendMessage (POST /api/query) e
|                             downloadExport (GET /api/export/{id}/{format}).
|
+-- types/
|   +-- index.ts           <- Contratos TypeScript: interfaces QueryResponse e
|                             ChatMessage, e o tipo ExportFormat.
|
+-- app.vue                <- Raiz da aplicacao. Envolve todas as paginas com
|                             <UApp> (necessario para o sistema de toast do
|                             Nuxt UI) e inclui o <NuxtRouteAnnouncer>.
|
+-- nuxt.config.ts         <- Configuracao do Nuxt: modulos, runtimeConfig
|                             (apiBase), head da pagina e compatibilityDate.
|
+-- .env.example           <- Modelo de variaveis de ambiente. Deve ser copiado
                              para .env e preenchido antes de iniciar o projeto.
```

---

## 5. Composable `useChat`

**Arquivo:** `composables/useChat.ts`

O `useChat` e o nucleo logico do frontend. Ele encapsula todo o estado e as operacoes relacionadas a sessao de chat, expondo uma API limpa para os componentes consumidores.

### Estado gerenciado

| Propriedade | Tipo | Descricao |
|---|---|---|
| `messages` | `Readonly<Ref<ChatMessage[]>>` | Lista de todas as mensagens da sessao atual (usuario, assistente e erros). Exposto como readonly para evitar mutacoes externas diretas. |
| `loading` | `Readonly<Ref<boolean>>` | `true` enquanto a requisicao ao backend esta em andamento. Exposto como readonly. |
| `error` | `Readonly<Ref<string \| null>>` | Armazena a ultima mensagem de erro, ou `null` se nao houver erro. |

### Funcao `sendMessage(question: string)`

Fluxo de execucao:

1. Valida se `question` nao esta vazia e se nao ha requisicao em andamento (`loading.value === false`).
2. Cria imediatamente dois objetos `ChatMessage` na lista:
   - **Mensagem do usuario** com `role: 'user'` e o texto da pergunta.
   - **Placeholder do assistente** com `role: 'assistant'`, `content: ''` e `loading: true`. Esse placeholder e o que exibe o skeleton na interface.
3. Define `loading.value = true` e `error.value = null`.
4. Chama `$fetch<QueryResponse>` com `POST ${apiBase}/api/query` passando `{ question }` no corpo.
5. **Em caso de sucesso**: preenche o placeholder do assistente com `naturalLanguageResponse` e `queryResponse` vindos da API. Define `loading: false` no placeholder.
6. **Em caso de erro**: altera o `role` do placeholder para `'error'`, preenche `content` com a mensagem de erro extraida de `err.data.error` ou `err.message`. Define `loading: false`.
7. Em ambos os casos (bloco `finally`): define `loading.value = false`.

### Funcao `downloadExport(queryId: string, format: ExportFormat)`

Fluxo de execucao:

1. Monta os mapas de MIME type e extensao de arquivo para os tres formatos suportados (`pdf`, `html`, `markdown`).
2. Executa `fetch` nativo (nao o `$fetch` do Nuxt) em `GET ${apiBase}/api/export/${queryId}/${format}`.
3. Verifica se a resposta foi bem-sucedida (`res.ok`). Se nao, lanca um `Error`.
4. Converte a resposta em `Blob` via `res.blob()`.
5. Cria uma URL de objeto (`URL.createObjectURL`) e um elemento `<a>` temporario.
6. Define o atributo `download` do link com o nome `consulta-{primeiros-8-chars-do-id}.{extensao}`.
7. Adiciona o link ao DOM, dispara o clique programaticamente e remove o link em seguida.
8. Revoga a URL de objeto para liberar memoria (`URL.revokeObjectURL`).
9. Em caso de erro, lanca novamente para que o chamador (a pagina `index.vue`) possa exibir o toast de erro.

### Funcao `clearHistory()`

Reseta `messages.value` para um array vazio e `error.value` para `null`. Afeta apenas a sessao em memoria; o historico persistido no backend nao e alterado.

---

## 6. Tipos TypeScript

**Arquivo:** `types/index.ts`

### Interface `QueryResponse`

Representa a resposta completa retornada pelo endpoint `POST /api/query` do backend.

```typescript
export interface QueryResponse {
  id: string                    // UUID da consulta, usado para exportacao
  question: string              // Pergunta original em linguagem natural
  generatedSql: string          // SQL gerado pela IA
  naturalLanguageResponse: string // Resposta em texto para exibir ao usuario
  success: boolean              // Indica se a consulta foi executada com sucesso
  errorMessage?: string         // Mensagem de erro do backend (opcional)
  createdAt: string             // Data/hora da criacao (ISO 8601)
  executionTimeMs: number       // Tempo de execucao total em milissegundos
}
```

### Interface `ChatMessage`

Representa uma mensagem individual na lista de chat da sessao. Esta interface e exclusiva do frontend — nao existe no backend.

```typescript
export interface ChatMessage {
  id: string                        // UUID gerado no frontend (crypto.randomUUID())
  role: 'user' | 'assistant' | 'error' // Papel da mensagem na conversa
  content: string                   // Texto da mensagem
  queryResponse?: QueryResponse     // Dados da API (so existe em mensagens 'assistant')
  timestamp: Date                   // Momento em que a mensagem foi criada
  loading?: boolean                 // true enquanto aguarda resposta da API
}
```

**Notas sobre o campo `role`:**
- `'user'`: mensagem enviada pelo usuario.
- `'assistant'`: resposta bem-sucedida do backend, renderizada como Markdown.
- `'error'`: falha na requisicao, exibida como `UAlert` vermelho.

### Tipo `ExportFormat`

Union type que restringe os formatos de exportacao aceitos:

```typescript
export type ExportFormat = 'pdf' | 'html' | 'markdown'
```

Usado tanto no dropdown de exportacao (`ChatMessage.vue`) quanto na funcao `downloadExport` do composable para garantir type safety nos mapas de MIME e extensao.

---

## 7. Configuracao e Setup

### Pre-requisitos

| Requisito | Versao minima |
|---|---|
| Node.js | 20.x ou superior |
| npm | 10.x ou superior (incluido com Node.js 20) |
| Backend .NET rodando | Qualquer URL acessivel pelo navegador |

### Passo a passo

**1. Clone o repositorio e navegue ate o diretorio do frontend:**

```bash
cd src/frontend/llm-chat
```

**2. Instale as dependencias:**

```bash
npm install
```

O script `postinstall` executa `nuxt prepare` automaticamente, gerando os tipos TypeScript do Nuxt.

**3. Configure as variaveis de ambiente:**

Copie o arquivo de exemplo e edite-o com a URL real do backend:

```bash
cp .env.example .env
```

Edite o arquivo `.env`:

```env
NUXT_PUBLIC_API_BASE=http://localhost:5000
```

**4. Inicie o servidor de desenvolvimento:**

```bash
npm run dev
```

A aplicacao estara disponivel em **http://localhost:3000**.

### Variaveis de ambiente

| Variavel | Padrao | Descricao |
|---|---|---|
| `NUXT_PUBLIC_API_BASE` | `http://localhost:5000` | URL base da API .NET do backend. O prefixo `NUXT_PUBLIC_` e obrigatorio para que o valor seja acessivel no lado do cliente (browser). Se a variavel nao for definida, o valor padrao configurado em `nuxt.config.ts` e utilizado. |

### Comandos disponiveis

| Comando | Descricao |
|---|---|
| `npm run dev` | Inicia o servidor de desenvolvimento com hot-reload e Nuxt DevTools habilitados. |
| `npm run build` | Gera a build de producao otimizada (SSR) na pasta `.output/`. |
| `npm run generate` | Gera a build estatica (SPA) pre-renderizada. Util para deploy em CDN. |
| `npm run preview` | Serve a build de producao localmente para validacao antes do deploy. |

---

## 8. Integracao com o Backend

O frontend e um **cliente REST puro**. Ele nao possui banco de dados, nao persiste estado entre sessoes e nao implementa logica de negocio. Toda a persistencia e a inteligencia estao no backend .NET.

A URL base da API e lida em tempo de execucao via `useRuntimeConfig().public.apiBase`, o que permite apontar para diferentes ambientes (desenvolvimento, staging, producao) apenas alterando a variavel de ambiente, sem necessidade de rebuild.

### Endpoints consumidos

| Metodo | Endpoint | Chamado por | Descricao |
|---|---|---|---|
| `POST` | `/api/query` | `useChat.ts` — `sendMessage()` | Envia a pergunta em linguagem natural. Corpo: `{ question: string }`. Retorna um objeto `QueryResponse`. |
| `GET` | `/api/history?pageSize=30` | `ChatHistory.vue` — `useFetch` | Retorna a lista das ultimas consultas realizadas. Retorna `HistoryItem[]`. |
| `GET` | `/api/export/{queryId}/{format}` | `useChat.ts` — `downloadExport()` | Retorna o arquivo de exportacao da consulta como blob binario. `format` pode ser `pdf`, `html` ou `markdown`. |

### Contrato do endpoint `POST /api/query`

**Corpo da requisicao:**

```json
{
  "question": "Liste as 10 ultimas vendas do cliente Eduardo Moreira"
}
```

**Corpo da resposta esperada (200 OK):**

```json
{
  "id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "question": "Liste as 10 ultimas vendas do cliente Eduardo Moreira",
  "generatedSql": "SELECT TOP 10 ... FROM Vendas WHERE ...",
  "naturalLanguageResponse": "Aqui estao as 10 ultimas vendas do cliente Eduardo Moreira:\n\n| Data | Produto | Valor |\n...",
  "success": true,
  "errorMessage": null,
  "createdAt": "2026-03-06T14:30:00Z",
  "executionTimeMs": 843
}
```

### Contrato do endpoint `GET /api/history`

**Resposta esperada (200 OK):**

```json
[
  {
    "id": "a1b2c3d4-...",
    "question": "Liste as 10 ultimas vendas...",
    "success": true,
    "createdAt": "2026-03-06T14:30:00Z",
    "executionTimeMs": 843
  }
]
```

---

## 9. Componentes — Guia de Uso

### `ChatMessage.vue`

Renderiza uma unica mensagem no historico do chat. Trata quatro estados visuais distintos com base nas propriedades da mensagem recebida.

**Props:**

| Prop | Tipo | Obrigatorio | Descricao |
|---|---|---|---|
| `message` | `ChatMessage` | Sim | Objeto completo da mensagem a ser renderizada. |

**Eventos emitidos:**

| Evento | Payload | Descricao |
|---|---|---|
| `download` | `(id: string, format: ExportFormat)` | Emitido quando o usuario seleciona uma opcao no dropdown de exportacao. O `id` e o `queryResponse.id` e `format` e o formato escolhido. |

**Estados de renderizacao:**

| Condicao | O que e exibido |
|---|---|
| `message.role === 'user'` | Balao de chat alinhado a direita com fundo na cor primaria. Exibe o texto puro (sem Markdown). |
| `message.loading === true` | Balao de chat da IA com quatro linhas de skeleton animado e texto "Analisando e gerando resposta...". |
| `message.role === 'error'` | Componente `UAlert` vermelho com titulo "Erro ao processar consulta" e a mensagem de erro no descricao. |
| `message.role === 'assistant'` (padrao) | Card com o conteudo renderizado em Markdown via `v-html`, rodape com badge de tempo de execucao, botao "Ver SQL" (toggle), dropdown de exportacao e bloco de codigo SQL expansivel. |

**Detalhes internos:**

- O conteudo Markdown e computado via `marked.parse(message.content)` em uma `computed property`.
- O horario exibido abaixo de cada mensagem e formatado com `toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })`.
- O estado `sqlVisible` e local ao componente (nao e prop), controlado pelo botao de toggle.
- O botao "Copiar" no bloco SQL usa `navigator.clipboard.writeText()`.

**Exemplo de uso:**

```vue
<ChatMessage
  v-for="msg in messages"
  :key="msg.id"
  :message="msg"
  @download="handleDownload"
/>
```

---

### `ChatInput.vue`

Area de composicao de mensagens localizada na parte inferior da interface.

**Props:**

| Prop | Tipo | Obrigatorio | Descricao |
|---|---|---|---|
| `loading` | `boolean` | Sim | Quando `true`, desabilita o textarea e o botao de envio e exibe o spinner no botao. |

**Eventos emitidos:**

| Evento | Payload | Descricao |
|---|---|---|
| `send` | `(question: string)` | Emitido quando o usuario pressiona Enter (sem Shift) ou clica no botao de envio. O payload e o texto da pergunta sem espacos extras. |

**Comportamento:**

- O textarea usa `autoresize` do Nuxt UI: comeca com 1 linha e cresce ate 6 linhas conforme o usuario digita.
- **Enter** (sem Shift) envia a mensagem e limpa o campo.
- **Shift + Enter** insere uma nova linha no texto.
- Os chips de sugestao so aparecem quando `input` esta vazio E `loading` e `false`.
- Clicar em um chip de sugestao preenche o campo (funcao `useExample`) mas nao envia automaticamente — o usuario ainda precisa pressionar Enter ou clicar no botao.
- O botao de envio fica desabilitado quando o campo esta vazio ou quando `loading` e `true`.

**Sugestoes de exemplo (hardcoded):**

```typescript
const examples = [
  'Liste as 10 ultimas vendas do cliente Eduardo Moreira',
  'Qual o total de vendas por mes no ultimo trimestre?',
  'Quais os 5 produtos mais vendidos este ano?',
  'Liste os clientes com pedidos em aberto ha mais de 30 dias'
]
```

**Exemplo de uso:**

```vue
<ChatInput :loading="loading" @send="handleSend" />
```

---

### `ChatHistory.vue`

Sidebar de historico de consultas. Busca dados da API e os exibe em lista clicavel.

**Props:** Nenhuma.

**Eventos emitidos:**

| Evento | Payload | Descricao |
|---|---|---|
| `select` | `(question: string)` | Emitido quando o usuario clica em um item do historico. O payload e o texto da pergunta original. |

**Metodos expostos (via `defineExpose`):**

| Metodo | Descricao |
|---|---|
| `refresh()` | Forca uma nova busca dos dados na API. Chamado pela pagina `index.vue` apos cada `sendMessage` para manter o historico atualizado. |

**Comportamento:**

- Usa `useFetch` do Nuxt com a URL `${apiBase}/api/history?pageSize=30`.
- Durante o carregamento (`pending === true`), exibe 5 skeletons (`USkeleton`).
- Se a lista estiver vazia (`!history?.length`), exibe o texto "Nenhuma consulta realizada ainda.".
- Cada item exibe: texto da pergunta (truncado em 2 linhas com `line-clamp-2`), data formatada em `pt-BR` e tempo de execucao em ms.
- Consultas com `success === false` exibem um icone de exclamacao vermelho.
- O botao de refresh no topo da sidebar exibe um spinner enquanto `pending` e `true`.

**Exemplo de uso:**

```vue
<ChatHistory ref="historyRef" @select="handleHistorySelect" />
<!-- Para acionar o refresh externamente: -->
<!-- historyRef.value?.refresh() -->
```

---

## 10. Personalizacao

### Como mudar o tema (dark/light)

O tema e controlado pelo modulo `@nuxt/ui` via `useColorMode()`. O componente `UColorModeButton` no header ja oferece a alternancia. Para definir o tema padrao ao inicializar a aplicacao, adicione a configuracao em `nuxt.config.ts`:

```typescript
// nuxt.config.ts
export default defineNuxtConfig({
  colorMode: {
    preference: 'dark',   // 'dark' | 'light' | 'system'
    fallback: 'dark'
  }
})
```

Para alterar as cores primarias do tema (botoes, badges, icones), configure o tema do `@nuxt/ui` no arquivo `app.config.ts` (crie-o na raiz do projeto se nao existir):

```typescript
// app.config.ts
export default defineAppConfig({
  ui: {
    primary: 'violet'   // qualquer cor do Tailwind: blue, green, violet, etc.
  }
})
```

### Como alterar os exemplos de perguntas

Ha dois locais com exemplos de perguntas hardcoded:

**1. Chips de sugestao no ChatInput** — edite o array `examples` em `components/ChatInput.vue`:

```typescript
// components/ChatInput.vue
const examples = [
  'Sua pergunta de exemplo 1',
  'Sua pergunta de exemplo 2',
  'Sua pergunta de exemplo 3',
  'Sua pergunta de exemplo 4'
]
```

**2. Cards na tela inicial** — edite o array inline em `pages/index.vue`, dentro do `v-for` do estado vazio:

```vue
<!-- pages/index.vue -->
v-for="example in [
  'Sua pergunta de exemplo A',
  'Sua pergunta de exemplo B',
  'Sua pergunta de exemplo C'
]"
```

### Como apontar para outra URL de backend

Edite o arquivo `.env` na raiz do projeto frontend:

```env
# Desenvolvimento local
NUXT_PUBLIC_API_BASE=http://localhost:5000

# Staging
NUXT_PUBLIC_API_BASE=https://api-staging.suaempresa.com

# Producao
NUXT_PUBLIC_API_BASE=https://api.suaempresa.com
```

A variavel e lida em `nuxt.config.ts` via `process.env.NUXT_PUBLIC_API_BASE`. O prefixo `NUXT_PUBLIC_` garante que o valor seja exposto ao bundle do cliente (navegador). Nao e necessario rebuild da aplicacao para trocar a URL em ambiente de producao se o deploy utilizar variaveis de ambiente do servidor (Docker, Kubernetes, etc.).

Se precisar de configuracoes diferentes por ambiente sem variaveis de ambiente, crie arquivos `.env.development`, `.env.staging` e `.env.production` — o Nuxt carrega automaticamente o arquivo correspondente ao modo de execucao (`NODE_ENV`).
