<script setup lang="ts">
import { marked } from 'marked'
import type { ChatMessage, ExportFormat } from '~/types'

const props = defineProps<{ message: ChatMessage }>()
const emit = defineEmits<{ download: [id: string, format: ExportFormat] }>()

const sqlVisible = ref(false)

const renderedContent = computed(() =>
  props.message.content ? marked.parse(props.message.content) as string : ''
)

const formattedTime = computed(() =>
  props.message.timestamp.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })
)

const exportItems = [
  [
    { label: 'Baixar PDF', icon: 'i-heroicons-document-arrow-down', value: 'pdf' as ExportFormat },
    { label: 'Baixar HTML', icon: 'i-heroicons-code-bracket', value: 'html' as ExportFormat },
    { label: 'Baixar Markdown', icon: 'i-heroicons-document-text', value: 'markdown' as ExportFormat }
  ]
]

function handleDownload(format: ExportFormat) {
  if (props.message.queryResponse?.id) {
    emit('download', props.message.queryResponse.id, format)
  }
}
</script>

<template>
  <!-- Mensagem do usuário -->
  <div v-if="message.role === 'user'" class="flex justify-end mb-4">
    <div class="max-w-[78%]">
      <div class="bg-primary text-white rounded-2xl rounded-tr-sm px-4 py-3 shadow-sm">
        <p class="text-sm leading-relaxed whitespace-pre-wrap">{{ message.content }}</p>
      </div>
      <p class="text-right text-xs text-gray-400 mt-1 pr-1">{{ formattedTime }}</p>
    </div>
  </div>

  <!-- Loading skeleton -->
  <div v-else-if="message.loading" class="flex items-start gap-3 mb-4">
    <div class="w-8 h-8 rounded-full bg-primary/10 flex items-center justify-center flex-shrink-0 mt-1">
      <UIcon name="i-heroicons-cpu-chip" class="text-primary w-4 h-4" />
    </div>
    <div class="flex-1 max-w-[78%]">
      <UCard class="p-0">
        <div class="p-4 space-y-2">
          <USkeleton class="h-4 w-3/4" />
          <USkeleton class="h-4 w-full" />
          <USkeleton class="h-4 w-5/6" />
          <USkeleton class="h-4 w-2/3" />
        </div>
      </UCard>
      <p class="text-xs text-gray-400 mt-1 pl-1">Analisando e gerando resposta...</p>
    </div>
  </div>

  <!-- Mensagem de erro -->
  <div v-else-if="message.role === 'error'" class="flex items-start gap-3 mb-4">
    <div class="w-8 h-8 rounded-full bg-red-100 flex items-center justify-center flex-shrink-0 mt-1">
      <UIcon name="i-heroicons-exclamation-triangle" class="text-red-500 w-4 h-4" />
    </div>
    <div class="flex-1 max-w-[78%]">
      <UAlert
        icon="i-heroicons-exclamation-circle"
        color="red"
        variant="soft"
        :description="message.content"
        title="Erro ao processar consulta"
      />
      <p class="text-xs text-gray-400 mt-1 pl-1">{{ formattedTime }}</p>
    </div>
  </div>

  <!-- Resposta do assistente -->
  <div v-else class="flex items-start gap-3 mb-4">
    <div class="w-8 h-8 rounded-full bg-primary/10 flex items-center justify-center flex-shrink-0 mt-1">
      <UIcon name="i-heroicons-cpu-chip" class="text-primary w-4 h-4" />
    </div>
    <div class="flex-1 max-w-[78%]">
      <UCard>
        <!-- Resposta em linguagem natural (renderizada como Markdown) -->
        <div
          class="prose prose-sm max-w-none dark:prose-invert prose-p:my-2 prose-headings:my-3 prose-table:text-xs"
          v-html="renderedContent"
        />

        <!-- Rodapé com SQL e ações -->
        <template #footer>
          <div class="flex items-center justify-between flex-wrap gap-2">
            <div class="flex items-center gap-2">
              <UBadge
                v-if="message.queryResponse"
                color="gray"
                variant="soft"
                size="xs"
                :label="`${message.queryResponse.executionTimeMs}ms`"
                icon="i-heroicons-clock"
              />
              <UButton
                v-if="message.queryResponse?.generatedSql"
                size="xs"
                variant="ghost"
                color="gray"
                :icon="sqlVisible ? 'i-heroicons-eye-slash' : 'i-heroicons-code-bracket'"
                :label="sqlVisible ? 'Ocultar SQL' : 'Ver SQL'"
                @click="sqlVisible = !sqlVisible"
              />
            </div>

            <!-- Dropdown de exportação -->
            <UDropdownMenu
              v-if="message.queryResponse?.id"
              :items="exportItems"
              @select="(item: any) => handleDownload(item.value)"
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

          <!-- SQL expandível -->
          <Transition name="slide-down">
            <div v-if="sqlVisible && message.queryResponse?.generatedSql" class="mt-3">
              <div class="bg-gray-900 rounded-lg overflow-hidden">
                <div class="flex items-center justify-between px-3 py-2 bg-gray-800">
                  <span class="text-xs text-gray-400 font-mono">SQL Gerado</span>
                  <UButton
                    size="xs"
                    variant="ghost"
                    color="gray"
                    icon="i-heroicons-clipboard"
                    label="Copiar"
                    @click="() => navigator.clipboard.writeText(message.queryResponse!.generatedSql)"
                  />
                </div>
                <pre class="p-3 text-xs text-green-400 font-mono overflow-x-auto whitespace-pre-wrap">{{ message.queryResponse.generatedSql }}</pre>
              </div>
            </div>
          </Transition>
        </template>
      </UCard>
      <p class="text-xs text-gray-400 mt-1 pl-1">{{ formattedTime }}</p>
    </div>
  </div>
</template>

<style scoped>
.slide-down-enter-active,
.slide-down-leave-active {
  transition: all 0.2s ease;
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
  max-height: 400px;
}
</style>
