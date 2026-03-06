<script setup lang="ts">
/**
 * ChatHistory — Sidebar com histórico de consultas vindas da API.
 * Expõe o método `refresh` para que o pai possa atualizar após nova mensagem.
 */

const config = useRuntimeConfig()
const apiBase = config.public.apiBase

const emit = defineEmits<{ select: [question: string] }>()

interface HistoryItem {
  id: string
  question: string
  success: boolean
  createdAt: string
  executionTimeMs: number
}

const { data: history, refresh, pending } = await useFetch<HistoryItem[]>(
  `${apiBase}/api/history?pageSize=30`,
  { default: () => [] }
)

// Formata a data de criação para exibição localizada
function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString('pt-BR', {
    day: '2-digit',
    month: '2-digit',
    year: '2-digit'
  })
}

defineExpose({ refresh })
</script>

<template>
  <div class="flex flex-col h-full">
    <!-- Cabeçalho da sidebar -->
    <div class="px-4 py-3 border-b border-gray-200 dark:border-gray-800 flex items-center justify-between flex-shrink-0">
      <div class="flex items-center gap-2">
        <UIcon name="i-heroicons-clock" class="w-4 h-4 text-gray-500 dark:text-gray-400" />
        <h2 class="text-sm font-semibold text-gray-700 dark:text-gray-300">Histórico</h2>
      </div>
      <UButton
        icon="i-heroicons-arrow-path"
        size="xs"
        variant="ghost"
        color="neutral"
        :loading="pending"
        aria-label="Atualizar histórico"
        @click="() => refresh()"
      />
    </div>

    <!-- Lista de itens -->
    <div class="flex-1 overflow-y-auto p-2 space-y-1">
      <!-- Skeletons de loading — elementos separados para evitar conflito de v-if/v-for -->
      <template v-if="pending">
        <USkeleton v-for="i in 6" :key="`skel-${i}`" class="h-14 rounded-lg" />
      </template>

      <!-- Estado vazio -->
      <div
        v-else-if="!history?.length"
        class="flex flex-col items-center justify-center py-10 px-4 text-center"
      >
        <div class="w-10 h-10 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center mb-3">
          <UIcon name="i-heroicons-inbox" class="w-5 h-5 text-gray-400" />
        </div>
        <p class="text-xs text-gray-400 leading-relaxed">
          Nenhuma consulta realizada ainda.
        </p>
      </div>

      <!-- Itens do histórico -->
      <button
        v-for="item in history"
        :key="item.id"
        class="w-full text-left px-3 py-2.5 rounded-lg hover:bg-gray-100 dark:hover:bg-gray-800 transition-colors group"
        @click="emit('select', item.question)"
      >
        <div class="flex items-start justify-between gap-2">
          <p class="text-xs text-gray-700 dark:text-gray-300 line-clamp-2 flex-1 leading-relaxed">
            {{ item.question }}
          </p>
          <!-- Ícone vermelho para consultas que falharam -->
          <UIcon
            v-if="!item.success"
            name="i-heroicons-exclamation-circle"
            class="w-3.5 h-3.5 text-red-400 flex-shrink-0 mt-0.5"
            aria-label="Consulta com erro"
          />
        </div>
        <p class="text-xs text-gray-400 mt-1">
          {{ formatDate(item.createdAt) }}
          <span class="mx-1">·</span>
          {{ item.executionTimeMs }}ms
        </p>
      </button>
    </div>
  </div>
</template>
