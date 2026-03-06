export interface QueryResponse {
  id: string
  question: string
  generatedSql: string
  naturalLanguageResponse: string
  success: boolean
  errorMessage?: string
  createdAt: string
  executionTimeMs: number
}

export interface ChatMessage {
  id: string
  role: 'user' | 'assistant' | 'error'
  content: string
  queryResponse?: QueryResponse
  timestamp: Date
  loading?: boolean
}

export type ExportFormat = 'pdf' | 'html' | 'markdown'
