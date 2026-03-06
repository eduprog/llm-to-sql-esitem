<script setup lang="ts">
/**
 * ChatInput — Área de entrada de texto com chips de sugestão,
 * textarea com autoresize e botão de envio.
 * Enter envia; Shift+Enter insere nova linha.
 */

const props = defineProps<{ loading: boolean }>()
const emit = defineEmits<{ send: [question: string] }>()

const input = ref('')

// Exemplos de perguntas exibidos como chips quando o campo está vazio
const suggestions = [
  'Liste as 10 últimas vendas',
  'Produto mais vendido no mês',
  'Faturamento por cliente em 2025',
  'Clientes com pedidos em aberto'
]

function submit() {
  const question = input.value.trim()
  if (!question || props.loading) return
  emit('send', question)
  input.value = ''
}

function handleKeydown(event: KeyboardEvent) {
  if (event.key === 'Enter' && !event.shiftKey) {
    event.preventDefault()
    submit()
  }
}

function useSuggestion(text: string) {
  input.value = text
}
</script>

<template>
  <div class="border-t border-gray-200 dark:border-gray-800 bg-white dark:bg-gray-900 px-4 py-3">
    <!-- Chips de sugestão — visíveis apenas quando o campo está vazio e não está carregando -->
    <Transition name="fade">
      <div
        v-if="!input && !loading"
        class="flex flex-wrap gap-2 mb-3"
        aria-label="Sugestões de perguntas"
      >
        <button
          v-for="suggestion in suggestions"
          :key="suggestion"
          type="button"
          class="text-xs px-3 py-1.5 rounded-full border border-gray-200 dark:border-gray-700 text-gray-500 dark:text-gray-400 hover:border-primary-500 hover:text-primary-600 dark:hover:border-primary-400 dark:hover:text-primary-400 transition-colors cursor-pointer bg-transparent"
          @click="useSuggestion(suggestion)"
        >
          {{ suggestion }}
        </button>
      </div>
    </Transition>

    <!-- Campo de entrada + botão -->
    <div class="flex gap-2 items-end">
      <UTextarea
        v-model="input"
        :rows="1"
        :maxrows="6"
        autoresize
        placeholder="Faça uma pergunta sobre seus dados... (Enter para enviar, Shift+Enter para nova linha)"
        class="flex-1"
        :disabled="loading"
        aria-label="Campo de pergunta"
        @keydown="handleKeydown"
      />
      <UButton
        icon="i-heroicons-paper-airplane"
        :loading="loading"
        :disabled="!input.trim() || loading"
        color="primary"
        size="lg"
        class="flex-shrink-0"
        aria-label="Enviar pergunta"
        @click="submit"
      />
    </div>

    <!-- Aviso de somente leitura -->
    <p class="text-xs text-gray-400 dark:text-gray-500 mt-2 text-center select-none">
      Consultas são somente leitura. Nenhuma modificação é feita no banco de dados.
    </p>
  </div>
</template>

<style scoped>
.fade-enter-active,
.fade-leave-active {
  transition: opacity 0.2s ease, transform 0.2s ease;
}
.fade-enter-from,
.fade-leave-to {
  opacity: 0;
  transform: translateY(-4px);
}
</style>
