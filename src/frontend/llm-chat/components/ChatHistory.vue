<script setup lang="ts">
/**
 * ChatHistory — Sidebar com histórico de consultas da API.
 * Expõe `refresh` para o pai chamar após nova mensagem enviada.
 *
 * Por que onMounted + $fetch em vez de useFetch?
 * ─────────────────────────────────────────────
 * useFetch com server:false agenda a execução via o sistema de hooks do Nuxt
 * (nuxtApp._asyncDataPromises). Em componentes aninhados (não pages), esse hook
 * pode não disparar na hidratação dependendo do contexto SSR. onMounted garante
 * execução cliente-only, determinística, sem depender do ciclo de data fetching
 * do Nuxt. $fetch (ofetch) usa a variável NUXT_PUBLIC_API_BASE configurada no
 * .env, resultando em: http://localhost:60588/api/history?page=1&pageSize=50
 */

const config = useRuntimeConfig()
const apiBase = config.public.apiBase   // valor: http://localhost:60588 (do .env)

const emit = defineEmits<{ select: [question: string] }>()

interface HistoryItem {
  id: string
  question: string
  success: boolean
  createdAt: string
  executionTimeMs: number
}

const history  = ref<HistoryItem[]>([])
const pending  = ref(false)
const fetchError = ref<string | null>(null)

async function refresh() {
  pending.value   = true
  fetchError.value = null
  try {
    const data = await $fetch<HistoryItem[]>(`${apiBase}/api/history`, {
      query: { page: 1, pageSize: 50 }   // parâmetros explícitos → auto-encoded pelo ofetch
    })
    history.value = data
  } catch (err: any) {
    // ofetch lança FetchError com .data contendo o ProblemDetails do ASP.NET
    fetchError.value =
      err?.data?.detail ??
      err?.data?.title  ??
      err?.message      ??
      'Erro ao carregar histórico.'
  } finally {
    pending.value = false
  }
}

onMounted(refresh)          // dispara imediatamente após o componente montar no DOM
defineExpose({ refresh })   // permite historyRef.value?.refresh() a partir do pai

function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString('pt-BR', {
    day: '2-digit', month: '2-digit', year: '2-digit'
  })
}
</script>

<template>
  <div class="flex flex-col h-full">

    <!-- Cabeçalho -->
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
        @click="refresh"
      />
    </div>

    <!-- Lista -->
    <div class="flex-1 overflow-y-auto p-2 space-y-1">

      <!-- Loading -->
      <template v-if="pending">
        <USkeleton v-for="i in 6" :key="`skel-${i}`" class="h-14 rounded-lg" />
      </template>

      <!-- Erro -->
      <div
        v-else-if="fetchError"
        class="flex flex-col items-center justify-center py-10 px-4 text-center gap-3"
      >
        <UIcon name="i-heroicons-exclamation-triangle" class="w-6 h-6 text-red-400" />
        <p class="text-xs text-red-400 leading-relaxed">{{ fetchError }}</p>
        <UButton size="xs" variant="ghost" color="neutral" label="Tentar novamente" @click="refresh" />
      </div>

      <!-- Vazio -->
      <div
        v-else-if="!history.length"
        class="flex flex-col items-center justify-center py-10 px-4 text-center"
      >
        <div class="w-10 h-10 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center mb-3">
          <UIcon name="i-heroicons-inbox" class="w-5 h-5 text-gray-400" />
        </div>
        <p class="text-xs text-gray-400 leading-relaxed">Nenhuma consulta realizada ainda.</p>
      </div>

      <!-- Itens -->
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
