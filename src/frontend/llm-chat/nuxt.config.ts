export default defineNuxtConfig({
  devtools: { enabled: true },

  sourcemap: {
    server: true,
    client: true
  },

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
      // IMPORTANTE: target deve ser só o host:porta.
      // O Nitro usa h3.proxyRequest que faz joinURL(target, requestPath).
      // Com target 'http://localhost:60588/api' e request '/api/query',
      // resultaria em '/api/api/query' (404). Sem o path, fica correto: '/api/query'.
      '/api': {
        target: 'http://localhost:60588',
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
