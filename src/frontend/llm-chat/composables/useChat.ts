import type { ChatMessage, ExportFormat, QueryResponse } from '~/types'

export function useChat() {
  const config = useRuntimeConfig()
  const apiBase = config.public.apiBase

  const messages = ref<ChatMessage[]>([])
  const loading = ref(false)
  const error = ref<string | null>(null)

  /**
   * Atualiza uma mensagem no array via substituição por índice.
   *
   * Por que não mutação direta (assistantMsg.content = '...')?
   * Após push() em um array reativo, mutações na referência original
   * não passam pelo `set` trap do Proxy Vue 3, logo o template não
   * re-renderiza. Substituir via índice dispara o set trap corretamente.
   */
  function updateMessage(id: string, patch: Partial<ChatMessage>) {
    const idx = messages.value.findIndex(m => m.id === id)
    if (idx !== -1) {
      messages.value[idx] = { ...messages.value[idx], ...patch }
    }
  }

  async function sendMessage(question: string) {
    if (!question.trim() || loading.value) return

    const userMsg: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      content: question.trim(),
      timestamp: new Date()
    }

    // Placeholder de loading — id fixo para o updateMessage posterior
    const assistantId = crypto.randomUUID()
    const assistantMsg: ChatMessage = {
      id: assistantId,
      role: 'assistant',
      content: '',
      timestamp: new Date(),
      loading: true
    }

    messages.value.push(userMsg, assistantMsg)
    loading.value = true
    error.value = null

    try {
      // Timeout de 10 minutos para LLMs locais (Ollama pode demorar)
      // URL: /api/query → proxiado pelo Nitro devProxy para http://localhost:60588/api/query
      const response = await $fetch<QueryResponse>(`${apiBase}/api/query`, {
        method: 'POST',
        body: { question: question.trim() },
        headers: { 'Content-Type': 'application/json' },
        timeout: 600_000
      })

      // Substitui via índice → dispara set trap do Proxy → reatividade garantida
      updateMessage(assistantId, {
        content: response.naturalLanguageResponse,
        queryResponse: response,
        loading: false
      })
    } catch (err: unknown) {
      // Backend ASP.NET retorna ProblemDetails: { detail, title, status }
      const anyErr = err as Record<string, any>
      const message =
        anyErr?.data?.detail ??
        anyErr?.data?.message ??
        anyErr?.data?.error ??
        anyErr?.message ??
        'Erro ao processar sua consulta.'

      updateMessage(assistantId, {
        role: 'error',
        content: message,
        loading: false
      })
      error.value = message
    } finally {
      loading.value = false
    }
  }

  async function downloadExport(queryId: string, format: ExportFormat) {
    const extMap: Record<ExportFormat, string> = {
      pdf: 'pdf',
      html: 'html',
      markdown: 'md'
    }

    const res = await fetch(`${apiBase}/api/export/${queryId}/${format}`)
    if (!res.ok) throw new Error(`Erro ao exportar: ${res.statusText}`)

    const blob = await res.blob()
    const url = URL.createObjectURL(blob)
    const anchor = document.createElement('a')
    anchor.href = url
    anchor.download = `consulta-${queryId.slice(0, 8)}.${extMap[format]}`
    document.body.appendChild(anchor)
    anchor.click()
    document.body.removeChild(anchor)
    URL.revokeObjectURL(url)
  }

  function clearHistory() {
    messages.value = []
    error.value = null
  }

  return {
    messages: readonly(messages),
    loading: readonly(loading),
    error: readonly(error),
    sendMessage,
    downloadExport,
    clearHistory
  }
}
