import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import { viteStaticCopy } from 'vite-plugin-static-copy'

const csp = [
  "default-src 'self'",
  "script-src 'self' 'wasm-unsafe-eval'",
  "worker-src 'self' blob:",
  "style-src 'self' 'unsafe-inline'",
  "img-src 'self' data: blob:",
  "connect-src 'self' blob:",
].join('; ')

// Build only: the dev server injects inline scripts that this policy would block.
const cspMeta = {
  name: 'csp-meta',
  apply: 'build',
  transformIndexHtml: () => [
    { tag: 'meta', attrs: { 'http-equiv': 'Content-Security-Policy', content: csp }, injectTo: 'head-prepend' },
  ],
}

// Some static hosts serve .mjs with a type that browsers refuse for module workers.
const rolldownOptions = {
  output: {
    assetFileNames: ({ names }) => names.some((name) => name.endsWith('.mjs'))
      ? 'assets/[name]-[hash].js' : 'assets/[name]-[hash][extname]',
  },
}

export default defineConfig(({ mode }) => ({
  // Relative, so the same build works under /viewer/ and on any static host folder.
  base: './',
  plugins: [
    react(),
    cspMeta,
    viteStaticCopy({
      // web-ifc looks the file up by name, so it cannot go through hashed assets.
      targets: [{ src: 'node_modules/web-ifc/web-ifc.wasm', dest: 'wasm', rename: { stripBase: true } }],
    }),
  ],
  worker: { format: 'es', rolldownOptions },
  build: {
    outDir: mode === 'static' ? 'dist' : '../BimPlatform.API/wwwroot/viewer',
    emptyOutDir: true,
    rolldownOptions,
  },
  server: {
    port: 5173,
    proxy: { '/api': 'http://localhost:5251' },
  },
}))
