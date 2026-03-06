export default defineNuxtConfig({
  devtools: { enabled: true },

  modules: ['@nuxt/ui'],

  // CSS global — inclui @plugin para @tailwindcss/typography (Tailwind v4)
  css: ['~/assets/css/main.css'],

  runtimeConfig: {
    public: {
      apiBase: ''
    }
  },

  nitro: {
    devProxy: {
      '/api': {
        target: 'http://localhost:60588/api',
        changeOrigin: true
      }
    }
  },

  app: {
    head: {
      title: 'LLM to SQL — Consulta Inteligente',
      meta: [
        { charset: 'utf-8' },
        { name: 'viewport', content: 'width=device-width, initial-scale=1' }
      ]
    }
  },

  compatibilityDate: '2025-01-01'
})
