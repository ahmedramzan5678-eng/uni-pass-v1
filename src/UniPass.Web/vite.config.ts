import { fileURLToPath, URL } from 'node:url'
import { defineConfig } from 'vitest/config'
import { loadEnv } from 'vite'
import react from '@vitejs/plugin-react'
import tailwind from '@tailwindcss/vite'
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), 'UNIPASS_')
  const target = process.env.UNIPASS_API_ORIGIN || env.UNIPASS_API_ORIGIN || 'http://127.0.0.1:5186'
  if (!/^https?:\/\/(?:127\.0\.0\.1|localhost):\d{1,5}$/.test(target))
    throw new Error('Choose a loopback API origin with its port.')
  const proxy = { '^/api(?:/|$)': { target, changeOrigin: true, followRedirects: false } }
  return {
    plugins: [react(), tailwind()],
    resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
    server: {
      fs: {
        deny: [
          '.env',
          '.env.*',
          '**/*.{crt,pem}',
          '**/.git/**',
          '**/.isolated/**',
          '**/tests/host/**',
          '**/docs/**',
        ],
      },
      host: '127.0.0.1',
      port: 5173,
      strictPort: true,
      proxy,
      cors: false,
    },
    preview: { host: '127.0.0.1', port: 4173, strictPort: true, proxy, cors: false },
    test: {
      environment: 'jsdom',
      include: ['src/**/*.test.{ts,tsx}'],
      setupFiles: ['./src/tests/setup.ts'],
      maxWorkers: 2,
    },
  }
})
