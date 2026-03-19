# Guia de Debug — Frontend Nuxt 3 + Vue 3 + TypeScript

> **Projeto:** LLM to SQL — Consulta Inteligente
> **Stack:** Nuxt 3.21 · Vue 3.5 · Vite 7.3 · TypeScript 5.7 · @nuxt/ui v3 · Tailwind CSS v4
> **Frontend root:** `src/frontend/llm-chat/`
> **Atualizado em:** 2026-03-18

---

## Sumário

1. [Pré-requisitos](#1-pré-requisitos)
2. [Como funciona o source map no Vite/Nuxt 3](#2-como-funciona-o-source-map-no-vitenuxt-3)
3. [Configurações disponíveis no launch.json](#3-configurações-disponíveis-no-launchjson)
4. [Guia passo a passo: debug client-side](#4-guia-passo-a-passo-debug-client-side)
5. [Debug do servidor Nuxt/Nitro](#5-debug-do-servidor-nuxtnítro)
6. [Modo Attach (Chrome já aberto)](#6-modo-attach-chrome-já-aberto)
7. [Problemas comuns e soluções](#7-problemas-comuns-e-soluções)
8. [Inspecionar estado reativo Vue 3 no DevTools](#8-inspecionar-estado-reativo-vue-3-no-devtools)
9. [Debug de requisições da API](#9-debug-de-requisições-da-api)

---

## 1. Pré-requisitos

### Extensões obrigatórias no VS Code

| Extensão | ID no Marketplace | Finalidade |
|---|---|---|
| **Volar** (Vue - Official) | `Vue.volar` | Suporte a `.vue`, TypeScript em templates, type-checking |
| **JavaScript Debugger** | nativo no VS Code | Debugger Chrome/Edge/Node (já incluso) |
| **TypeScript + JavaScript** | `ms-vscode.vscode-typescript-next` | Recomendado para TS 5.7+ |

> **Importante:** Se a extensão Vetur estiver instalada, desative-a. Vetur e Volar são incompatíveis no mesmo workspace.

### Extensões recomendadas do projeto

O arquivo `.vscode/extensions.json` já lista as extensões recomendadas. Ao abrir o workspace, o VS Code perguntará se deseja instalá-las.

### O que precisa estar rodando antes do debug

Para debug **client-side** (configurações Chrome/Edge):

```bash
# Terminal 1 — dentro de src/frontend/llm-chat/
npm run dev
# Aguarde: "Nuxt ready in Xms" e "Local: http://localhost:3000"
```

Para debug **client-side + server-side simultâneo**, use o Compound (veja seção 3) — ele inicia o dev server automaticamente.

Para debug **apenas do servidor Nitro**, use a config "Nuxt Dev Server (Node debug)" — ela substitui o `npm run dev` normal.

### Versão do Node.js

Verifique que está usando Node.js 20+ (LTS):

```bash
node --version
# Esperado: v20.x.x ou v22.x.x
```

### Backend opcional mas recomendado

O proxy Nitro (`/api/*`) encaminha para `http://localhost:60588`. Se o backend .NET não estiver rodando, as chamadas de API retornarão 502. Para debug puramente de UI isso não é bloqueante, mas para testar o fluxo completo:

```bash
# Em src/backend/LlmToSql.Api/
dotnet run
# Deve aparecer: "Now listening on: http://localhost:60588"
```

---

## 2. Como funciona o source map no Vite/Nuxt 3

### O problema fundamental

O browser não executa arquivos `.vue` ou `.ts` diretamente. O Vite transpila tudo para JavaScript puro antes de servir. O **source map** é o mecanismo que permite ao debugger saber que "esta linha do bundle JS compilado corresponde à linha 47 do arquivo `useChat.ts` original".

### Por que o Vite usa `/@fs/<caminho absoluto>`

Quando o Vite serve um arquivo que está **fora do root da aplicação** (ou para evitar ambiguidade de caminhos em sistemas de arquivos), ele usa o prefixo virtual `/@fs/` seguido do caminho absoluto no disco:

```
# Exemplo: arquivo em D:\trab\estudos\dotnet\...\useChat.ts
# Servido como:
http://localhost:3000/@fs/D:/trab/estudos/dotnet/.../useChat.ts
```

O source map gerado pelo Vite referencia esse caminho `/@fs/...` como `sources`. Quando o VS Code recebe o source map do browser, ele precisa traduzir `/@fs/D:/trab/estudos/...` de volta para um caminho absoluto no disco — isso é feito pelo `sourceMapPathOverrides`.

### O prefixo `/_nuxt/`

O Nuxt 3 serve os módulos da aplicação (páginas, componentes, composables) com o prefixo `/_nuxt/`. Esses são os arquivos dentro do `webRoot` configurado no `launch.json`:

```
# URL no browser:
http://localhost:3000/_nuxt/composables/useChat.ts

# O override mapeia para:
${workspaceFolder}/src/frontend/llm-chat/composables/useChat.ts
```

O prefixo `/.nuxt/` (sem underline antes) cobre os arquivos gerados automaticamente pelo Nuxt dentro da pasta `.nuxt/` (tipos virtuais, rotas geradas, plugins auto-importados).

### Como o VS Code resolve breakpoints via `sourceMapPathOverrides`

Os `sourceMapPathOverrides` no `launch.json` são pares `"padrão-URL": "caminho-disco"`. O VS Code aplica os overrides da lista na ordem em que aparecem, usando o primeiro que casar (glob `*`):

```json
"sourceMapPathOverrides": {
  "/@fs/*":    "/*",
  "/_nuxt/*":  "${workspaceFolder}/src/frontend/llm-chat/*",
  "/.nuxt/*":  "${workspaceFolder}/src/frontend/llm-chat/.nuxt/*"
}
```

- `"/@fs/*" → "/*"` — remove o prefixo `/@fs` e mantém o caminho absoluto do disco intacto (funciona em Windows pois `/*` captura `D:/...`)
- `"/_nuxt/*" → "${workspaceFolder}/src/frontend/llm-chat/*"` — mapeia os módulos da app para o disco
- `"/.nuxt/*" → ".../.nuxt/*"` — mapeia os arquivos gerados

### Diagrama do fluxo

```
┌─────────────────────────────────────────────────────────────────────┐
│                     FLUXO COMPLETO DE SOURCE MAP                    │
└─────────────────────────────────────────────────────────────────────┘

  Você escreve:                    Vite transpila:
  ┌─────────────────┐              ┌──────────────────────────────────┐
  │ useChat.ts      │   ──────►    │ bundle.js (JavaScript puro)      │
  │ linha 53:       │              │ linha 1842: const r=await $f(...) │
  │ await $fetch(…) │              └────────────────┬─────────────────┘
  └─────────────────┘                               │
                                                    │ + gera source map
                                                    ▼
                                  ┌──────────────────────────────────┐
                                  │ bundle.js.map                    │
                                  │ {                                │
                                  │   "sources": [                   │
                                  │     "/@fs/D:/trab/.../useChat.ts"│
                                  │   ],                             │
                                  │   "mappings": "...VLQ encoded..."│
                                  │ }                                │
                                  └────────────────┬─────────────────┘
                                                   │
                         Browser executa bundle.js │
                         e envia source map ao      │
                         Chrome DevTools Protocol   │
                                                   ▼
                                  ┌──────────────────────────────────┐
                                  │ VS Code recebe via CDP:          │
                                  │ "source: /@fs/D:/trab/.../useChat│
                                  │  linha bundle: 1842"             │
                                  └────────────────┬─────────────────┘
                                                   │
                         sourceMapPathOverrides     │
                         "/@fs/*" → "/*"            │
                                                   ▼
                                  ┌──────────────────────────────────┐
                                  │ VS Code resolve para disco:      │
                                  │ D:/trab/.../useChat.ts           │
                                  │ linha 53 ← breakpoint ativo!    │
                                  └──────────────────────────────────┘
```

### Por que breakpoints aparecem como círculos vazios (unbound)

Um breakpoint "unbound" (círculo vazio cinza) significa que o VS Code não conseguiu mapear o arquivo do breakpoint para nenhuma source no bundle carregado. Causas mais comuns:

1. O dev server ainda não inicializou completamente quando o Chrome abriu
2. O `webRoot` ou os `sourceMapPathOverrides` estão errados
3. O arquivo não foi carregado ainda pelo browser (navegue até a rota que usa o componente)
4. O Vite regenerou o bundle após uma mudança de código (HMR) — os source maps antigos ficam stale

---

## 3. Configurações disponíveis no launch.json

O arquivo `.vscode/launch.json` contém 4 configurações individuais e 1 compound.

### Tabela de configurações

| Nome | Tipo | Quando usar |
|---|---|---|
| **Frontend: Chrome (Nuxt dev)** | `chrome` launch | Caso de uso mais comum. Abre uma nova janela do Chrome com o debugger conectado. O dev server deve estar rodando em outro terminal. |
| **Frontend: Edge (Nuxt dev)** | `msedge` launch | Idêntico ao Chrome, mas útil quando o Chrome já está aberto para uso pessoal e você não quer misturar sessões. |
| **Frontend: Attach Chrome (porta 9222)** | `chrome` attach | Quando você já tem o Chrome rodando com `--remote-debugging-port=9222`. Permite reusar a aba aberta sem recarregar. Ver [seção 6](#6-modo-attach-chrome-já-aberto). |
| **Frontend: Nuxt Dev Server (Node debug)** | `node` launch | Debug do lado servidor: plugins Nitro, server routes, `nuxt.config.ts`, middleware SSR, o próprio devProxy. Substitui o `npm run dev`. |
| **Frontend: Dev Server + Chrome** | compound | Inicia o Node debug E o Chrome em sequência. Aguarde "Nuxt ready" no terminal antes de interagir. Para quem quer debugar cliente e servidor simultaneamente. |

### Detalhes da config Chrome

```json
{
  "type": "chrome",
  "request": "launch",
  "name": "Frontend: Chrome (Nuxt dev)",
  "url": "http://localhost:3000",
  "webRoot": "${workspaceFolder}/src/frontend/llm-chat",
  "sourceMapPathOverrides": {
    "/@fs/*":    "/*",
    "/_nuxt/*":  "${workspaceFolder}/src/frontend/llm-chat/*",
    "/.nuxt/*":  "${workspaceFolder}/src/frontend/llm-chat/.nuxt/*"
  },
  "sourceMaps": true,
  "skipFiles": [
    "<node_internals>/**",
    "**/node_modules/**",
    "**/.nuxt/dist/**"
  ]
}
```

O campo `skipFiles` garante que o debugger não entre em arquivos do Node.js internos, das dependências ou dos arquivos de distribuição gerados pelo Nuxt — apenas o código-fonte da aplicação será stepado.

---

## 4. Guia passo a passo: debug client-side

Este é o cenário mais frequente: você quer pausar a execução em um composable ou componente Vue durante uma interação do usuário.

### Passo 1 — Iniciar o dev server

Abra um terminal integrado no VS Code (`Ctrl+` `` ` ``) e execute:

```bash
cd src/frontend/llm-chat
npm run dev
```

Aguarde a mensagem:
```
Nuxt ready in XXXms
Local: http://localhost:3000
```

Não feche este terminal. O dev server precisa ficar rodando.

### Passo 2 — Abrir o painel Run & Debug

Pressione `Ctrl+Shift+D` ou clique no ícone de "play com bug" na barra lateral esquerda.

### Passo 3 — Selecionar a configuração

No dropdown no topo do painel Run & Debug, selecione:

```
Frontend: Chrome (Nuxt dev)
```

Pressione `F5` ou clique no botão verde de play.

Uma nova janela do Chrome abrirá com `http://localhost:3000` carregado.

### Passo 4 — Colocar um breakpoint em composable .ts

Abra `src/frontend/llm-chat/composables/useChat.ts`.

Vá até a linha 53 (a chamada `$fetch`):

```typescript
const response = await $fetch<QueryResponse>(`${apiBase}/api/query`, {
```

Clique na coluna à esquerda do número da linha para adicionar um breakpoint (ponto vermelho). O círculo deve ficar sólido (não vazio), indicando que o VS Code mapeou o arquivo corretamente.

### Passo 5 — Colocar um breakpoint em componente .vue

Abra `src/frontend/llm-chat/pages/index.vue`.

Vá até a função `handleSend` (linha 49):

```typescript
async function handleSend(question: string) {
  await sendMessage(question)
```

Coloque um breakpoint na linha do `await sendMessage(question)`.

> **Nota sobre arquivos .vue:** O VS Code precisa que o arquivo esteja mapeado via source map. Breakpoints no bloco `<script setup>` funcionam normalmente. Breakpoints dentro de expressões do `<template>` geralmente não funcionam — use `console.log` ou `logpoints` nesses casos.

### Passo 6 — Disparar o breakpoint

Na janela do Chrome que abriu, digite uma consulta no campo de input (ex: "Liste os produtos") e pressione Enter.

O VS Code deve entrar em foco com a execução pausada na linha do breakpoint.

### Passo 7 — Inspecionar refs reativas no painel Variables

Com a execução pausada, o painel **Variables** no Run & Debug mostrará as variáveis no escopo atual.

Para refs reativas do Vue 3 (composables), observe que o painel mostrará o objeto `Ref`:

```
messages: RefImpl {__v_isRef: true, _rawValue: Array(2), _value: Proxy(Array)}
```

Para ver o valor real, expanda `_value` ou `_rawValue`. Em composables com `readonly()`, você verá um `ReadonlyRefImpl`.

Dica: no console do Chrome DevTools (aba Console da janela de debug), você pode acessar variáveis do escopo do breakpoint diretamente — mais conveniente para inspecionar arrays e objetos aninhados.

### Passo 8 — Usar o Watch para monitorar `messages.value`

No painel **Watch** (ainda no Run & Debug), clique no ícone `+` e adicione a expressão:

```
messages.value
```

O painel Watch avaliará a expressão em cada pausa e mostrará o array atualizado de mensagens.

Outras expressões úteis para adicionar ao Watch:

```
loading.value
error.value
messages.value.length
messages.value[messages.value.length - 1]
```

### Passo 9 — Usar logpoints (não pausam, apenas logam)

Logpoints são breakpoints que imprimem uma mensagem no console sem pausar a execução. Ideais para monitorar fluxos sem interromper o UX.

Para criar um logpoint:
1. Clique com o botão direito na margem da linha
2. Selecione "Add Logpoint..."
3. Digite a mensagem entre `{}` para interpolar expressões:

```
[useChat] sendMessage chamado com: {question}, loading: {loading.value}
```

A mensagem aparecerá no **Debug Console** do VS Code (não no Console do Chrome).

### Passo 10 — Usar conditional breakpoints

Para pausar apenas em condições específicas:

1. Clique com o botão direito no breakpoint existente
2. Selecione "Edit Breakpoint..."
3. Selecione "Expression" e digite:

```typescript
messages.value.length > 2 && loading.value === false
```

O breakpoint só pausará quando a condição for verdadeira. Útil para capturar estados específicos sem ter que passar por dezenas de iterações.

### Comandos de stepping

| Tecla | Ação |
|---|---|
| `F5` | Continuar execução |
| `F10` | Step Over (próxima linha, não entra na função) |
| `F11` | Step Into (entra na função chamada) |
| `Shift+F11` | Step Out (sai da função atual) |
| `Shift+F5` | Parar debug |

---

## 5. Debug do servidor Nuxt/Nitro

O servidor Nitro é o runtime Node.js que executa o Nuxt em dev mode. Ele é responsável pelo SSR, pelo devProxy que redireciona `/api/*` para o backend .NET, pelos server routes e pelos plugins de servidor.

### Quando usar o debug do servidor

- O devProxy não está encaminhando as requisições corretamente
- Você tem um `server/plugins/` ou `server/routes/` que precisa debugar
- Há um problema em um `useAsyncData` com `server: true`
- Você quer inspecionar as variáveis de ambiente do runtime Nitro

### Como iniciar

Selecione a configuração `Frontend: Nuxt Dev Server (Node debug)` e pressione `F5`.

Isso executa:

```bash
node --inspect node_modules/.bin/nuxt dev
```

O terminal integrado mostrará a URL do inspector Node.js:

```
Debugger listening on ws://127.0.0.1:9229/...
```

O VS Code conectará automaticamente a esse inspector.

### Onde colocar breakpoints para o proxy

O devProxy do Nitro é configurado em `nuxt.config.ts`:

```typescript
nitro: {
  devProxy: {
    '/api': {
      target: 'http://localhost:60588',
      changeOrigin: true
    }
  }
}
```

Para interceptar o proxy, você precisa criar um server middleware. Crie o arquivo `src/frontend/llm-chat/server/middleware/log.ts`:

```typescript
// server/middleware/log.ts — apenas para debug, remova após uso
export default defineEventHandler((event) => {
  if (event.path.startsWith('/api')) {
    console.log('[Nitro proxy]', event.method, event.path)
    // Coloque um breakpoint nesta linha para inspecionar event
  }
})
```

### Nota sobre o Compound

O compound `Frontend: Dev Server + Chrome` inicia tanto o Node debug quanto o Chrome. Isso permite colocar breakpoints tanto no servidor (Nitro) quanto no cliente (Vue) ao mesmo tempo. É o modo mais poderoso mas também o mais pesado em recursos.

---

## 6. Modo Attach (Chrome já aberto)

O modo attach é útil quando você está desenvolvendo ativamente e não quer que o VS Code abra/feche janelas do Chrome a cada sessão de debug.

### Iniciar o Chrome com remote debugging

No Windows, abra um prompt de comando (não PowerShell) e execute:

```cmd
"C:\Program Files\Google\Chrome\Application\chrome.exe" ^
  --remote-debugging-port=9222 ^
  --user-data-dir="%TEMP%\chrome-debug-llm"
```

O parâmetro `--user-data-dir` é obrigatório — ele cria um perfil isolado para debug, evitando conflito com extensões e sessões do seu Chrome pessoal.

### Conectar o VS Code

Com o Chrome já rodando e aberto em `http://localhost:3000`:

1. No VS Code, selecione `Frontend: Attach Chrome (porta 9222)`
2. Pressione `F5`
3. O VS Code irá listar as abas abertas — selecione a aba do `localhost:3000`

### Quando usar

- Você quer manter o histórico de navegação e estado da aplicação entre sessões de debug
- Você tem extensões específicas instaladas no perfil de debug (ex: Vue DevTools)
- Você está investigando um bug que só aparece após uma sequência específica de ações — manter a aba aberta evita ter que reproduzir do zero

### Limitação

Se o Chrome for fechado e reaberto, você precisa reiniciá-lo com os flags de remote debugging. O attach falhará se o Chrome estiver rodando sem o `--remote-debugging-port`.

---

## 7. Problemas comuns e soluções

| Problema | Causa provável | Solução |
|---|---|---|
| **Breakpoint aparece como círculo vazio (unbound)** | Source map não mapeou o arquivo ainda, ou o bundle não carregou | Navegue até a página/componente que usa o arquivo. Se persistir, verifique se `sourceMapPathOverrides` está correto para o seu OS. No Windows, confirme que `"/@fs/*": "/*"` resolve para `D:/...` |
| **Breakpoint para em arquivo errado** | Source map com referência desatualizada após HMR | Pare o debug (`Shift+F5`), salve o arquivo para forçar recompile, reinicie com `F5` |
| **"Cannot connect to runtime process"** | Chrome não iniciou na porta correta, ou dev server não estava pronto | Verifique se `http://localhost:3000` abre no browser antes de iniciar o debug. Confira se outro processo usa a porta 9222 |
| **Breakpoint em .vue não funciona** | Breakpoints em expressões de template não são suportados pelo Vite source map | Mova a lógica para uma função no `<script setup>` ou use `console.log` / logpoints |
| **"Source map not found" no terminal** | O arquivo `.map` não foi gerado (modo produção acidental) | Confirme que está rodando `npm run dev` e não `npm run build` |
| **Variables mostra `Proxy` em vez do valor** | Vue 3 usa Proxy para reatividade | Expanda o `Proxy` no painel ou use a expressão `JSON.parse(JSON.stringify(variable))` no Watch |
| **Dev server reinicia durante debug** | HMR reconectando | Normal. O breakpoint pode precisar ser re-hit. Continue com `F5` |
| **Attach falha imediatamente** | Chrome sem `--remote-debugging-port` | Feche o Chrome e reinicie com o flag correto |

### O `debugger` statement como fallback garantido

Quando nenhuma configuração de source map funciona para um arquivo específico, o `debugger` statement é a solução infalível:

```typescript
// composables/useChat.ts
async function sendMessage(question: string) {
  debugger // <-- pausa aqui SEMPRE quando DevTools está aberto
  if (!question.trim() || loading.value) return
  // ...
}
```

O `debugger` funciona diretamente nas ferramentas de desenvolvedor do Chrome (F12) sem depender de nenhuma configuração do VS Code. Para usar com VS Code, basta ter qualquer sessão de debug ativa (não precisa nem de breakpoint configurado).

> Lembre-se de remover os `debugger` statements antes de commitar. Configure um lint rule (`no-debugger`) para detectar isso automaticamente.

---

## 8. Inspecionar estado reativo Vue 3 no DevTools

### Vue DevTools (extensão do browser)

Instale a extensão **Vue DevTools** no Chrome ou Edge:
- Chrome: [Vue.js devtools na Chrome Web Store](https://chrome.google.com/webstore/detail/vuejs-devtools)
- Edge: disponível via Microsoft Edge Add-ons

A extensão adiciona uma aba "Vue" no Chrome DevTools (F12).

### O que você pode fazer com Vue DevTools

- **Components**: inspecionar a árvore de componentes (equivalente ao DOM tree mas para Vue). Clique em `ChatMessage`, `ChatInput`, etc. para ver props, emits e dados locais
- **Timeline**: registrar eventos Vue (atualizações reativas, hooks de ciclo de vida) com timestamps
- **Pinia**: se você migrar para Pinia no futuro, o estado de cada store fica visível e editável em tempo real

Para este projeto, o composable `useChat` não usa Pinia — o estado é local ao composable. Para inspecionar via Vue DevTools, clique no componente `pages/index.vue` na aba Components e expanda as variáveis do setup.

### VS Code debugger vs Vue DevTools — quando usar cada um

| Situação | Use |
|---|---|
| Debugar lógica assíncrona, promises, fluxo de try/catch | VS Code debugger (breakpoints + step) |
| Inspecionar estado reativo atual de um componente | Vue DevTools (aba Components) |
| Verificar se props chegaram corretas a um filho | Vue DevTools |
| Debugar middleware Nitro / server routes | VS Code debugger (config Node) |
| Rastrear quando e por que um componente re-renderizou | Vue DevTools (aba Timeline) |
| Inspecionar headers e payload de requisições HTTP | Chrome DevTools (aba Network) |

### Ativar as devtools do Nuxt

O `nuxt.config.ts` já tem `devtools: { enabled: true }`. Isso habilita o painel Nuxt DevTools (ícone no canto inferior direito da página em dev). O Nuxt DevTools oferece:

- **Components**: todos os componentes registrados e sua localização no disco
- **Imports**: auto-imports ativos (composables, componentes)
- **Routes**: roteamento atual
- **Server routes**: endpoints Nitro ativos
- **Virtual files**: arquivos gerados automaticamente em `.nuxt/`

---

## 9. Debug de requisições da API

### Fluxo da requisição neste projeto

```
ChatInput.vue
    │ emit('send', question)
    ▼
pages/index.vue — handleSend()
    │ await sendMessage(question)
    ▼
composables/useChat.ts — sendMessage()
    │ $fetch('/api/query', { method: 'POST', body: {...} })
    ▼
Nitro devProxy (nuxt.config.ts)
    │ /api/* → http://localhost:60588/api/*
    ▼
LlmToSql.Api (.NET 10) — POST /api/query
    │ retorna QueryResponse
    ▼
useChat.ts — updateMessage(assistantId, { content: response.naturalLanguageResponse })
    ▼
ChatMessage.vue — renderiza resposta
```

### Interceptar com breakpoint antes da chamada

Em `src/frontend/llm-chat/composables/useChat.ts`, coloque um breakpoint na linha 53:

```typescript
// linha 52 — breakpoint aqui para inspecionar o payload antes de enviar
const response = await $fetch<QueryResponse>(`${apiBase}/api/query`, {
  method: 'POST',
  body: { question: question.trim() },
  headers: { 'Content-Type': 'application/json' },
  timeout: 600_000
})
```

Com a execução pausada, inspecione no Watch:
- `question` — o texto que será enviado
- `apiBase` — deve ser `""` em dev (o proxy usa path relativo `/api`)
- `messages.value` — estado atual antes da resposta

### Interceptar com breakpoint depois da chamada

Para inspecionar o `response` do backend, coloque um breakpoint na linha 61:

```typescript
// linha 61 — breakpoint aqui para inspecionar o response completo
updateMessage(assistantId, {
  content: response.naturalLanguageResponse,
  queryResponse: response,
  loading: false
})
```

No Watch, adicione `response` para ver o objeto `QueryResponse` completo com os campos `naturalLanguageResponse`, `sqlQuery`, `queryId`, etc.

### Usar a aba Network do Chrome DevTools

Para inspecionar headers, payload e resposta HTTP bruta:

1. Abra o Chrome que foi lançado pelo VS Code
2. Pressione `F12` → aba **Network**
3. Filtre por `fetch` ou pesquise `/api/query`
4. Clique na requisição para ver:
   - **Headers**: Content-Type, Authorization se houver
   - **Payload**: o JSON `{ "question": "..." }` enviado
   - **Response**: o JSON retornado pelo backend
   - **Timing**: tempo de TTFB, download, etc.

### Debugar erros de API

O `useChat.ts` trata erros do backend capturando o campo `data` do erro (formato ProblemDetails do ASP.NET):

```typescript
// linha 68-74
const anyErr = err as Record<string, any>
const message =
  anyErr?.data?.detail ??
  anyErr?.data?.message ??
  anyErr?.data?.error ??
  anyErr?.message ??
  'Erro ao processar sua consulta.'
```

Para debugar erros, coloque um breakpoint no `catch` (linha 67) e inspecione `err` no painel Variables. O objeto de erro do `$fetch` tem a propriedade `data` com o corpo da resposta HTTP de erro.

### Testar o proxy diretamente

Para confirmar que o devProxy está funcionando, abra o terminal com o dev server rodando e acesse diretamente:

```bash
curl -X POST http://localhost:3000/api/query \
  -H "Content-Type: application/json" \
  -d '{"question":"teste"}'
```

Se retornar resposta do backend, o proxy está configurado corretamente. Se retornar 502, o backend .NET não está rodando.

---

## Referências

- [Documentação oficial: Vite — Source Maps](https://vitejs.dev/config/build-options.html#build-sourcemap)
- [VS Code: Debugging in VS Code](https://code.visualstudio.com/docs/editor/debugging)
- [VS Code: Debugger for Chrome — sourceMapPathOverrides](https://github.com/microsoft/vscode-js-debug/blob/main/OPTIONS.md)
- [Nuxt 3: Server Routes & Middleware](https://nuxt.com/docs/guide/directory-structure/server)
- [Nitro: Dev Proxy](https://nitro.build/config#devproxy)
- [Vue DevTools](https://devtools.vuejs.org/)
