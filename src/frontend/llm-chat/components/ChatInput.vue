<script setup lang="ts">
const props = defineProps<{ loading: boolean }>()
const emit = defineEmits<{ send: [question: string] }>()

const input = ref('')

const examples = [
  'Liste as 10 últimas vendas do cliente Eduardo Moreira',
  'Qual o total de vendas por mês no último trimestre?',
  'Quais os 5 produtos mais vendidos este ano?',
  'Liste os clientes com pedidos em aberto há mais de 30 dias'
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

function useExample(example: string) {
  input.value = example
}
</script>

<template>
  <div class="border-t border-gray-200 dark:border-gray-800 bg-white dark:bg-gray-950 p-4">
    <!-- Sugestões de exemplos (só aparecem quando campo está vazio) -->
    <div v-if="!input && !loading" class="flex flex-wrap gap-2 mb-3">
      <button
        v-for="example in examples"
        :key="example"
        class="text-xs px-3 py-1.5 rounded-full border border-gray-200 dark:border-gray-700 text-gray-500 dark:text-gray-400 hover:border-primary hover:text-primary transition-colors cursor-pointer"
        @click="useExample(example)"
      >
        {{ example }}
      </button>
    </div>

    <!-- Área de input -->
    <div class="flex gap-3 items-end">
      <UTextarea
        v-model="input"
        :rows="1"
        :maxrows="6"
        autoresize
        placeholder="Faça uma pergunta sobre seus dados... (Enter para enviar, Shift+Enter para nova linha)"
        class="flex-1"
        :disabled="loading"
        @keydown="handleKeydown"
      />
      <UButton
        icon="i-heroicons-paper-airplane"
        :loading="loading"
        :disabled="!input.trim() || loading"
        color="primary"
        size="lg"
        class="flex-shrink-0 mb-0.5"
        @click="submit"
      />
    </div>
    <p class="text-xs text-gray-400 mt-2 text-center">
      Consultas são somente leitura. Nenhuma modificação é feita no banco de dados.
    </p>
  </div>
</template>
