import tailwindcss from '@tailwindcss/vite'
import vue from '@vitejs/plugin-vue'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  plugins: [vue(), tailwindcss()],
  test: {
    environment: 'jsdom',
    env: {
      VITE_API_BASE_URL: 'http://localhost:5000',
      VITE_RECAPTCHA_SITE_KEY: 'test-site-key',
      VITE_FIREBASE_API_KEY: 'test-firebase-key',
      VITE_FIREBASE_AUTH_DOMAIN: 'test.firebaseapp.com',
      VITE_FIREBASE_PROJECT_ID: 'test-project',
      VITE_FIREBASE_APP_ID: '1:123:web:abc',
    },
  },
})
