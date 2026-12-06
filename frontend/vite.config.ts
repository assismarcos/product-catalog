import { fileURLToPath, URL } from 'node:url'

import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import vueDevTools from 'vite-plugin-vue-devtools'
import AutoImport from 'unplugin-auto-import/vite'
import Components from 'unplugin-vue-components/vite'
import { ElementPlusResolver } from 'unplugin-vue-components/resolvers'

// Element Plus CSS is imported once in main.ts, before the theme, so the resolver must not
// inject per-component styles that would load later and reset the theme variables (DD-03 §4).
const elementPlus = ElementPlusResolver({ importStyle: false })

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    vue(),
    vueDevTools(),
    AutoImport({ resolvers: [elementPlus], dts: 'src/auto-imports.d.ts' }),
    Components({ resolvers: [elementPlus], dts: 'src/components.d.ts' }),
  ],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  // Same-origin /api in dev, as nginx does in Docker, so the API needs no CORS (DD-03 §4).
  server: {
    proxy: {
      '/api': 'http://localhost:5080',
    },
  },
})
