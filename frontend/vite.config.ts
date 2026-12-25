import { createHash } from 'node:crypto'
import { fileURLToPath, URL } from 'node:url'
import { defineConfig, loadEnv, type Plugin } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

/**
 * Adds a Content-Security-Policy <meta> to the built index.html. It is built here rather than in
 * the web server config so it also applies when the files are served from S3/CloudFront, and so
 * it can name the API origin and hash the inline theme script.
 */
function contentSecurityPolicy(): Plugin {
  let apiOrigin = ''

  return {
    name: 'content-security-policy',
    apply: 'build',
    configResolved(config) {
      const env = loadEnv(config.mode, config.envDir || process.cwd(), 'VITE_')
      if (!env.VITE_API_BASE_URL) {
        throw new Error('Set VITE_API_BASE_URL to the API address before building, for example https://api.example.com')
      }
      apiOrigin = new URL(env.VITE_API_BASE_URL).origin
    },
    transformIndexHtml: {
      order: 'post',
      handler(html) {
        const inlineScripts = [...html.matchAll(/<script>([\s\S]*?)<\/script>/g)].map(
          (match) => `'sha256-${createHash('sha256').update(match[1]).digest('base64')}'`,
        )
        const socketOrigin = apiOrigin.replace(/^http/, 'ws')
        const policy = [
          "default-src 'self'",
          `script-src 'self' ${inlineScripts.join(' ')}`.trim(),
          "style-src 'self' 'unsafe-inline'",
          // Every image is uploaded to the LMS, so none load from other sites.
          `img-src 'self' data: blob: ${apiOrigin}`,
          "font-src 'self' data:",
          `connect-src 'self' ${apiOrigin} ${socketOrigin}`.trim(),
          "object-src 'none'",
          "base-uri 'self'",
          "form-action 'self'",
        ].join('; ')

        return html.replace('<head>', `<head>\n    <meta http-equiv="Content-Security-Policy" content="${policy}" />`)
      },
    },
  }
}

export default defineConfig({
  plugins: [react(), tailwindcss(), contentSecurityPolicy()],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: { port: 5173 },
})
