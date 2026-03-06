import type { ChatMessage, ExportFormat, QueryResponse } from '~/types'

export function useChat() {
  const config = useRuntimeConfig()
  const apiBase = config.public.apiBase

  const messages = ref<ChatMessage[]>([])
  const loading = ref(false)
  const error = ref<string | null>(null)

  async function sendMessage(question: string) {
    if (!question.trim() || loading.value) return

    const userMsg: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      content: question.trim(),
      timestamp: new Date()
    }

    // Mensagem placeholder enquanto aguarda resposta
    const assistantMsg: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'assistant',
      content: '',
      timestamp: new Date(),
      loading: true
    }

    messages.value.push(userMsg, assistantMsg)
    loading.value = true
    error.value = null

    try {
      // Timeout de 10 minutos para o Ollama, que pode demorar bastante
      const response = await $fetch<QueryResponse>(`${apiBase}/api/query`, {
        method: 'POST',
        body: { question: question.trim() },
        headers: { 'Content-Type': 'application/json' },
        timeout: 600_000
      })

      assistantMsg.content = response.naturalLanguageResponse
      assistantMsg.queryResponse = response
      assistantMsg.loading = false
    } catch (err: unknown) {
      // Backend ASP.NET retorna ProblemDetails: { detail, title, status }
      // Fallback para message genérico caso não seja ProblemDetails
      const anyErr = err as Record<string, any>
      const message =
        anyErr?.data?.detail ??
        anyErr?.data?.message ??
        anyErr?.data?.error ??
        anyErr?.message ??
        'Erro ao processar sua consulta.'

      assistantMsg.role = 'error'
      assistantMsg.content = message
      assistantMsg.loading = false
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
