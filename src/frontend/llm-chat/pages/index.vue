<script setup lang="ts">
import type { ExportFormat } from '~/types'

useHead({ title: 'LLM to SQL — Consulta Inteligente' })

const { messages, loading, sendMessage, downloadExport, clearHistory } = useChat()

const chatEndRef = ref<HTMLElement>()
const historyRef = ref()
const sidebarOpen = ref(true)

// Toast para feedback de exportação
const toast = useToast()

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
      color: 'green',
      icon: 'i-heroicons-check-circle'
    })
  } catch {
    toast.add({
      title: 'Erro ao exportar',
      description: 'Não foi possível gerar o arquivo. Tente novamente.',
      color: 'red',
      icon: 'i-heroicons-exclamation-circle'
    })
  }
}

async function handleSend(question: string) {
  await sendMessage(question)
  historyRef.value?.refresh()
  await nextTick()
  chatEndRef.value?.scrollIntoView({ behavior: 'smooth' })
}

function handleHistorySelect(question: string) {
  handleSend(question)
}

// Scroll para o fim quando mensagens mudam
watch(messages, async () => {
  await nextTick()
  chatEndRef.value?.scrollIntoView({ behavior: 'smooth' })
})
</script>

<template>
  <div class="flex h-screen bg-gray-50 dark:bg-gray-950 overflow-hidden">
    <!-- Sidebar — histórico -->
    <Transition name="sidebar">
      <aside
        v-if="sidebarOpen"
        class="w-72 flex-shrink-0 bg-white dark:bg-gray-900 border-r border-gray-200 dark:border-gray-800 flex flex-col"
      >
        <ChatHistory ref="historyRef" @select="handleHistorySelect" />
      </aside>
    </Transition>

    <!-- Área principal -->
    <div class="flex flex-col flex-1 min-w-0">
      <!-- Header -->
      <header class="bg-white dark:bg-gray-900 border-b border-gray-200 dark:border-gray-800 px-4 py-3 flex items-center gap-3">
        <UButton
          :icon="sidebarOpen ? 'i-heroicons-sidebar' : 'i-heroicons-bars-3'"
          variant="ghost"
          color="gray"
          size="sm"
          @click="sidebarOpen = !sidebarOpen"
        />
        <div class="flex items-center gap-2 flex-1">
          <UIcon name="i-heroicons-cpu-chip" class="text-primary w-5 h-5" />
          <h1 class="font-semibold text-gray-900 dark:text-white">LLM to SQL</h1>
          <UBadge label="Somente Leitura" color="green" variant="soft" size="xs" icon="i-heroicons-lock-closed" />
        </div>
        <UButton
          v-if="messages.length > 0"
          icon="i-heroicons-trash"
          variant="ghost"
          color="gray"
          size="sm"
          label="Limpar chat"
          @click="clearHistory"
        />
        <UColorModeButton size="sm" />
      </header>

      <!-- Mensagens -->
      <main class="flex-1 overflow-y-auto px-4 py-6">
        <!-- Estado inicial -->
        <div v-if="messages.length === 0" class="flex flex-col items-center justify-center h-full text-center max-w-md mx-auto">
          <div class="w-16 h-16 rounded-2xl bg-primary/10 flex items-center justify-center mb-4">
            <UIcon name="i-heroicons-chat-bubble-left-right" class="text-primary w-8 h-8" />
          </div>
          <h2 class="text-xl font-semibold text-gray-900 dark:text-white mb-2">
            Como posso ajudar?
          </h2>
          <p class="text-sm text-gray-500 dark:text-gray-400 leading-relaxed">
            Faça perguntas em linguagem natural sobre seus dados.
            A IA irá gerar e executar consultas SQL com acesso somente leitura.
          </p>
          <div class="mt-6 grid grid-cols-1 gap-2 w-full">
            <UCard
              v-for="example in [
                'Liste as 10 últimas vendas do cliente Eduardo Moreira',
                'Qual o produto mais vendido no último mês?',
                'Mostre o faturamento total por cliente em 2025'
              ]"
              :key="example"
              class="cursor-pointer hover:border-primary transition-colors text-left"
              @click="handleSend(example)"
            >
              <div class="flex items-center gap-2">
                <UIcon name="i-heroicons-sparkles" class="text-primary w-4 h-4 flex-shrink-0" />
                <p class="text-sm text-gray-600 dark:text-gray-400">{{ example }}</p>
              </div>
            </UCard>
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
          <div ref="chatEndRef" />
        </div>
      </main>

      <!-- Input -->
      <ChatInput :loading="loading" @send="handleSend" />
    </div>
  </div>
</template>

<style scoped>
.sidebar-enter-active,
.sidebar-leave-active {
  transition: all 0.25s ease;
  overflow: hidden;
}
.sidebar-enter-from,
.sidebar-leave-to {
  width: 0;
  opacity: 0;
}
.sidebar-enter-to,
.sidebar-leave-from {
  width: 18rem;
  opacity: 1;
}
</style>
