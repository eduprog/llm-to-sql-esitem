<script setup lang="ts">
/**
 * Página principal — layout estilo ChatGPT/Claude com:
 * - Sidebar retrátil com histórico
 * - Header fixo com badge "Somente Leitura", toggle sidebar, dark mode
 * - Área de mensagens scrollável com estado inicial
 * - Input fixo na base
 */
import type { ExportFormat } from '~/types'

useHead({ title: 'LLM to SQL — Consulta Inteligente' })

const { messages, loading, sendMessage, downloadExport, clearHistory } = useChat()
const colorMode = useColorMode()
const toast = useToast()

// Referências de DOM e componentes
const chatEndRef = ref<HTMLElement | null>(null)
const historyRef = ref<{ refresh: () => void } | null>(null)

// Estado da sidebar — aberta por padrão em desktop
const sidebarOpen = ref(true)

// Cards de exemplo para o estado inicial (grid 2 colunas)
const exampleCards = [
  {
    icon: 'i-heroicons-shopping-cart',
    label: 'Liste as 10 últimas vendas do cliente Eduardo Moreira'
  },
  {
    icon: 'i-heroicons-chart-bar',
    label: 'Qual o produto mais vendido no último mês?'
  },
  {
    icon: 'i-heroicons-currency-dollar',
    label: 'Mostre o faturamento total por cliente em 2025'
  },
  {
    icon: 'i-heroicons-users',
    label: 'Clientes com pedidos em aberto há mais de 30 dias'
  }
]

// Alterna entre dark e light mode
function toggleColorMode() {
  colorMode.preference = colorMode.value === 'dark' ? 'light' : 'dark'
}

async function handleSend(question: string) {
  await sendMessage(question)
  // Atualiza o histórico na sidebar e rola para o fim
  historyRef.value?.refresh()
  await nextTick()
  chatEndRef.value?.scrollIntoView({ behavior: 'smooth' })
}

async function handleDownload(id: string, format: ExportFormat) {
  const labels: Record<ExportFormat, string> = {
    pdf: 'PDF',
    html: 'HTML',
    markdown: 'Markdown'
  }
  try {
    await downloadExport(id, format)
    toast.add({
      title: 'Download iniciado',
      description: `Arquivo ${labels[format]} gerado com sucesso.`,
      color: 'success',
      icon: 'i-heroicons-check-circle'
    })
  } catch {
    toast.add({
      title: 'Erro ao exportar',
      description: 'Não foi possível gerar o arquivo. Tente novamente.',
      color: 'error',
      icon: 'i-heroicons-exclamation-circle'
    })
  }
}

// Rola para o fim quando novas mensagens chegam
watch(messages, async () => {
  await nextTick()
  chatEndRef.value?.scrollIntoView({ behavior: 'smooth' })
})
</script>

<template>
  <div class="flex h-screen bg-gray-50 dark:bg-gray-950 overflow-hidden">

    <!-- ======================= SIDEBAR ======================= -->
    <Transition name="sidebar">
      <aside
        v-if="sidebarOpen"
        class="w-70 flex-shrink-0 bg-white dark:bg-gray-900 border-r border-gray-200 dark:border-gray-800 flex flex-col"
        aria-label="Histórico de consultas"
      >
        <ChatHistory ref="historyRef" @select="handleSend" />
      </aside>
    </Transition>

    <!-- ======================= ÁREA PRINCIPAL ======================= -->
    <div class="flex flex-col flex-1 min-w-0">

      <!-- HEADER -->
      <header class="flex-shrink-0 bg-white dark:bg-gray-900 border-b border-gray-200 dark:border-gray-800 px-4 py-3 flex items-center gap-3">
        <!-- Toggle sidebar -->
        <UButton
          :icon="sidebarOpen ? 'i-heroicons-chevron-left' : 'i-heroicons-bars-3'"
          variant="ghost"
          color="neutral"
          size="sm"
          :aria-label="sidebarOpen ? 'Fechar sidebar' : 'Abrir sidebar'"
          @click="sidebarOpen = !sidebarOpen"
        />

        <!-- Logo + título + badge -->
        <div class="flex items-center gap-2 flex-1 min-w-0">
          <div class="w-8 h-8 rounded-lg bg-primary-100 dark:bg-primary-900/40 flex items-center justify-center flex-shrink-0">
            <UIcon name="i-heroicons-circle-stack" class="w-4 h-4 text-primary-500" />
          </div>
          <h1 class="font-semibold text-gray-900 dark:text-white truncate">LLM to SQL</h1>
          <UBadge
            label="Somente Leitura"
            color="success"
            variant="soft"
            size="xs"
            icon="i-heroicons-lock-closed"
            class="hidden sm:flex"
          />
        </div>

        <!-- Ações do header -->
        <div class="flex items-center gap-1">
          <!-- Limpar chat — só aparece quando há mensagens -->
          <Transition name="fade">
            <UButton
              v-if="messages.length > 0"
              icon="i-heroicons-trash"
              variant="ghost"
              color="neutral"
              size="sm"
              label="Limpar"
              class="hidden sm:flex"
              aria-label="Limpar histórico do chat"
              @click="clearHistory"
            />
          </Transition>

          <!-- Toggle dark mode — usando useColorMode sem UColorModeButton (pode não existir no v3) -->
          <UButton
            :icon="colorMode.value === 'dark' ? 'i-heroicons-sun' : 'i-heroicons-moon'"
            variant="ghost"
            color="neutral"
            size="sm"
            :aria-label="colorMode.value === 'dark' ? 'Ativar modo claro' : 'Ativar modo escuro'"
            @click="toggleColorMode"
          />
        </div>
      </header>

      <!-- ÁREA DE MENSAGENS -->
      <main class="flex-1 overflow-y-auto" aria-label="Conversa">
        <div class="px-4 py-6">

          <!-- Estado inicial — sem mensagens -->
          <div
            v-if="messages.length === 0"
            class="flex flex-col items-center justify-center min-h-[calc(100vh-200px)] text-center"
          >
            <!-- Ícone central -->
            <div class="w-16 h-16 rounded-2xl bg-primary-100 dark:bg-primary-900/40 flex items-center justify-center mb-5 shadow-sm">
              <UIcon name="i-heroicons-chat-bubble-left-right" class="w-8 h-8 text-primary-500" />
            </div>

            <h2 class="text-2xl font-semibold text-gray-900 dark:text-white mb-2">
              Como posso ajudar?
            </h2>
            <p class="text-sm text-gray-500 dark:text-gray-400 leading-relaxed max-w-sm mb-8">
              Faça perguntas em linguagem natural sobre seus dados.
              A IA irá gerar e executar consultas SQL com acesso somente leitura.
            </p>

            <!-- Grid de sugestões 2x2 -->
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3 w-full max-w-xl">
              <button
                v-for="card in exampleCards"
                :key="card.label"
                type="button"
                class="flex items-start gap-3 p-4 rounded-xl border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 text-left hover:border-primary-400 dark:hover:border-primary-500 hover:shadow-sm transition-all cursor-pointer group"
                @click="handleSend(card.label)"
              >
                <UIcon
                  :name="card.icon"
                  class="w-4 h-4 text-primary-500 flex-shrink-0 mt-0.5 group-hover:scale-110 transition-transform"
                />
                <p class="text-sm text-gray-600 dark:text-gray-400 leading-relaxed">
                  {{ card.label }}
                </p>
              </button>
            </div>
          </div>

          <!-- Lista de mensagens -->
          <div v-else class="max-w-3xl mx-auto">
            <ChatMessage
              v-for="msg in messages"
              :key="msg.id"
              :message="msg"
              @download="handleDownload"
            />
            <!-- Âncora para scroll automático -->
            <div ref="chatEndRef" class="h-1" aria-hidden="true" />
          </div>

        </div>
      </main>

      <!-- INPUT FIXO NA BASE -->
      <div class="flex-shrink-0">
        <ChatInput :loading="loading" @send="handleSend" />
      </div>

    </div>
  </div>
</template>

<style scoped>
/* Animação da sidebar retrátil */
.sidebar-enter-active,
.sidebar-leave-active {
  transition: width 0.25s ease, opacity 0.25s ease;
  overflow: hidden;
}
.sidebar-enter-from,
.sidebar-leave-to {
  width: 0;
  opacity: 0;
}
.sidebar-enter-to,
.sidebar-leave-from {
  width: 17.5rem;
  opacity: 1;
}

/* Fade suave para elementos que aparecem/desaparecem */
.fade-enter-active,
.fade-leave-active {
  transition: opacity 0.2s ease;
}
.fade-enter-from,
.fade-leave-to {
  opacity: 0;
}
</style>
