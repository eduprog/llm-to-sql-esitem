<script setup lang="ts">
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

defineExpose({ refresh })
</script>

<template>
  <div class="flex flex-col h-full">
    <div class="p-4 border-b border-gray-200 dark:border-gray-800 flex items-center justify-between">
      <h2 class="font-semibold text-sm text-gray-700 dark:text-gray-300">Histórico</h2>
      <UButton
        icon="i-heroicons-arrow-path"
        size="xs"
        variant="ghost"
        color="gray"
        :loading="pending"
        @click="refresh"
      />
    </div>

    <div class="flex-1 overflow-y-auto p-2">
      <USkeleton v-if="pending" v-for="i in 5" :key="i" class="h-12 mb-2" />

      <p v-else-if="!history?.length" class="text-xs text-gray-400 text-center mt-4 px-4">
        Nenhuma consulta realizada ainda.
      </p>

      <button
        v-for="item in history"
        :key="item.id"
        class="w-full text-left p-3 rounded-lg hover:bg-gray-100 dark:hover:bg-gray-800 transition-colors mb-1 group"
        @click="emit('select', item.question)"
      >
        <div class="flex items-start justify-between gap-2">
          <p class="text-xs text-gray-700 dark:text-gray-300 line-clamp-2 flex-1">
            {{ item.question }}
          </p>
          <UIcon
            v-if="!item.success"
            name="i-heroicons-exclamation-circle"
            class="text-red-400 w-3.5 h-3.5 flex-shrink-0 mt-0.5"
          />
        </div>
        <p class="text-xs text-gray-400 mt-1">
          {{ new Date(item.createdAt).toLocaleDateString('pt-BR') }}
          · {{ item.executionTimeMs }}ms
        </p>
      </button>
    </div>
  </div>
</template>
