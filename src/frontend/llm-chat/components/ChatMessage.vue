<script setup lang="ts">
/**
 * ChatMessage — Exibe uma mensagem do chat em um dos quatro estados:
 * user, loading, error, assistant.
 *
 * Corrigido: UDropdownMenu usa API do Nuxt UI v3 com items como array de arrays
 * de objetos com onSelect(). UCard sem slot #footer.
 */
import { marked } from 'marked'
import type { ChatMessage, ExportFormat } from '~/types'

const props = defineProps<{ message: ChatMessage }>()
const emit = defineEmits<{ download: [id: string, format: ExportFormat] }>()

// Controla visibilidade do bloco SQL
const sqlVisible = ref(false)
// Feedback visual ao copiar SQL
const copied = ref(false)

// Renderiza o conteúdo markdown em HTML
// marked.parseSync() garante retorno síncrono (evita cast forçado de Promise<string> no v15+)
const renderedContent = computed(() =>
  props.message.content ? marked.parseSync(props.message.content) : ''
)

// Horário formatado da mensagem
const formattedTime = computed(() =>
  props.message.timestamp.toLocaleTimeString('pt-BR', {
    hour: '2-digit',
    minute: '2-digit'
  })
)

// Itens do dropdown de exportação — API correta do Nuxt UI v3:
// array de arrays; cada item tem label, icon e onSelect como função
const exportItems = computed(() => [
  [
    {
      label: 'Baixar PDF',
      icon: 'i-heroicons-document-arrow-down',
      onSelect: () => handleDownload('pdf')
    },
    {
      label: 'Baixar HTML',
      icon: 'i-heroicons-code-bracket',
      onSelect: () => handleDownload('html')
    },
    {
      label: 'Baixar Markdown',
      icon: 'i-heroicons-document-text',
      onSelect: () => handleDownload('markdown')
    }
  ]
])

function handleDownload(format: ExportFormat) {
  if (props.message.queryResponse?.id) {
    emit('download', props.message.queryResponse.id, format)
  }
}

async function copySql() {
  if (!props.message.queryResponse?.generatedSql) return
  await navigator.clipboard.writeText(props.message.queryResponse.generatedSql)
  copied.value = true
  setTimeout(() => {
    copied.value = false
  }, 2000)
}
</script>

<template>
  <!-- ======================== MENSAGEM DO USUÁRIO ======================== -->
  <div v-if="message.role === 'user'" class="flex justify-end mb-5">
    <div class="max-w-[75%]">
      <!-- Bolha alinhada à direita, canto superior direito reto (rounded-tr-sm) -->
      <div class="bg-primary-500 text-white rounded-2xl rounded-tr-sm px-4 py-3 shadow-sm">
        <p class="text-sm leading-relaxed whitespace-pre-wrap">{{ message.content }}</p>
      </div>
      <p class="text-right text-xs text-gray-400 dark:text-gray-500 mt-1 pr-1">
        {{ formattedTime }}
      </p>
    </div>
  </div>

  <!-- ======================== LOADING SKELETON ======================== -->
  <div v-else-if="message.loading" class="flex items-start gap-3 mb-5">
    <!-- Avatar do assistente -->
    <div
      class="w-8 h-8 rounded-full bg-primary-100 dark:bg-primary-900/40 flex items-center justify-center flex-shrink-0 mt-1"
      aria-hidden="true"
    >
      <UIcon name="i-heroicons-cpu-chip" class="w-4 h-4 text-primary-500" />
    </div>

    <div class="flex-1 max-w-[75%]">
      <!-- Card skeleton -->
      <div class="bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 rounded-2xl p-4 shadow-sm space-y-2.5">
        <USkeleton class="h-3.5 w-3/4 rounded" />
        <USkeleton class="h-3.5 w-full rounded" />
        <USkeleton class="h-3.5 w-5/6 rounded" />
        <USkeleton class="h-3.5 w-2/3 rounded" />
      </div>
      <p class="text-xs text-gray-400 dark:text-gray-500 mt-1.5 pl-1 flex items-center gap-1">
        <UIcon name="i-lucide-loader-circle" class="w-3 h-3 animate-spin" />
        Gerando resposta...
      </p>
    </div>
  </div>

  <!-- ======================== MENSAGEM DE ERRO ======================== -->
  <div v-else-if="message.role === 'error'" class="flex items-start gap-3 mb-5">
    <!-- Avatar vermelho -->
    <div
      class="w-8 h-8 rounded-full bg-red-100 dark:bg-red-900/40 flex items-center justify-center flex-shrink-0 mt-1"
      aria-hidden="true"
    >
      <UIcon name="i-heroicons-exclamation-triangle" class="w-4 h-4 text-red-500" />
    </div>

    <div class="flex-1 max-w-[75%]">
      <!-- UAlert vermelho com a mensagem do ProblemDetails -->
      <UAlert
        icon="i-heroicons-exclamation-circle"
        color="error"
        variant="soft"
        title="Erro ao processar consulta"
        :description="message.content"
      />
      <p class="text-xs text-gray-400 dark:text-gray-500 mt-1.5 pl-1">
        {{ formattedTime }}
      </p>
    </div>
  </div>

  <!-- ======================== RESPOSTA DO ASSISTENTE ======================== -->
  <div v-else class="flex items-start gap-3 mb-5">
    <!-- Avatar do assistente -->
    <div
      class="w-8 h-8 rounded-full bg-primary-100 dark:bg-primary-900/40 flex items-center justify-center flex-shrink-0 mt-1"
      aria-hidden="true"
    >
      <UIcon name="i-heroicons-cpu-chip" class="w-4 h-4 text-primary-500" />
    </div>

    <div class="flex-1 max-w-[75%]">
      <!-- Card de resposta — sem slot #footer no Nuxt UI v3 -->
      <div class="bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 rounded-2xl shadow-sm overflow-hidden">
        <!-- Corpo: markdown renderizado -->
        <div class="px-4 pt-4 pb-3">
          <div
            class="prose prose-sm max-w-none dark:prose-invert prose-p:my-1.5 prose-headings:my-2 prose-table:text-xs"
            v-html="renderedContent"
          />
        </div>

        <!-- Rodapé com ações — div comum, sem slot #footer -->
        <div
          v-if="message.queryResponse"
          class="border-t border-gray-100 dark:border-gray-700 px-4 py-2.5"
        >
          <div class="flex items-center justify-between flex-wrap gap-2">
            <!-- Lado esquerdo: badge de tempo + botão Ver SQL -->
            <div class="flex items-center gap-2">
              <UBadge
                color="neutral"
                variant="soft"
                size="xs"
                :label="`${message.queryResponse.executionTimeMs}ms`"
                icon="i-heroicons-clock"
              />
              <UButton
                v-if="message.queryResponse.generatedSql"
                size="xs"
                variant="ghost"
                color="neutral"
                :icon="sqlVisible ? 'i-heroicons-eye-slash' : 'i-heroicons-code-bracket'"
                :label="sqlVisible ? 'Ocultar SQL' : 'Ver SQL'"
                @click="sqlVisible = !sqlVisible"
              />
            </div>

            <!-- Lado direito: dropdown de exportação (API correta Nuxt UI v3) -->
            <UDropdownMenu
              v-if="message.queryResponse.id"
              :items="exportItems"
            >
              <UButton
                size="xs"
                variant="soft"
                color="primary"
                icon="i-heroicons-arrow-down-tray"
                label="Exportar"
                trailing-icon="i-heroicons-chevron-down"
              />
            </UDropdownMenu>
          </div>

          <!-- Bloco SQL expansível com syntax highlighting -->
          <Transition name="slide-down">
            <div
              v-if="sqlVisible && message.queryResponse.generatedSql"
              class="mt-3 rounded-lg overflow-hidden border border-gray-700"
            >
              <!-- Barra do bloco SQL -->
              <div class="flex items-center justify-between px-3 py-2 bg-gray-800">
                <div class="flex items-center gap-1.5">
                  <UIcon name="i-heroicons-code-bracket" class="w-3.5 h-3.5 text-gray-400" />
                  <span class="text-xs text-gray-400 font-mono">SQL Gerado</span>
                </div>
                <UButton
                  size="xs"
                  variant="ghost"
                  color="neutral"
                  :icon="copied ? 'i-heroicons-check' : 'i-heroicons-clipboard'"
                  :label="copied ? 'Copiado!' : 'Copiar'"
                  @click="copySql"
                />
              </div>
              <!-- Código SQL -->
              <pre class="bg-gray-900 p-4 text-xs text-green-400 font-mono overflow-x-auto leading-relaxed whitespace-pre-wrap">{{ message.queryResponse.generatedSql }}</pre>
            </div>
          </Transition>
        </div>
      </div>

      <p class="text-xs text-gray-400 dark:text-gray-500 mt-1.5 pl-1">
        {{ formattedTime }}
      </p>
    </div>
  </div>
</template>

<style scoped>
/* Animação de expansão do bloco SQL */
.slide-down-enter-active,
.slide-down-leave-active {
  transition: all 0.22s ease;
  overflow: hidden;
}
.slide-down-enter-from,
.slide-down-leave-to {
  opacity: 0;
  max-height: 0;
}
.slide-down-enter-to,
.slide-down-leave-from {
  opacity: 1;
  max-height: 500px;
}
</style>
