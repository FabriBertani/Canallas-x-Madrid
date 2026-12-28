<script setup lang="ts">
import { computed, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { getFirebaseClientConfig } from '../config/environment'
import {
  AuthPermissionError,
  signInAdminWithEmail,
} from '../services/auth'
import { FirebaseError } from 'firebase/app'

const router = useRouter()
const route = useRoute()

const email = ref('')
const password = ref('')
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

const firebaseConfigured = computed(() => getFirebaseClientConfig() !== null)

const queryNotice = computed(() => {
  const error = route.query.error
  if (error === 'forbidden') {
    return 'Tu cuenta no tiene permisos de administrador.'
  }
  if (error === 'config') {
    return 'Firebase Auth no está configurado en este entorno.'
  }
  return null
})

function mapAuthError(err: unknown): string {
  if (err instanceof AuthPermissionError) {
    return err.message
  }
  if (err instanceof FirebaseError) {
    switch (err.code) {
      case 'auth/invalid-credential':
      case 'auth/wrong-password':
      case 'auth/user-not-found':
        return 'Correo o contraseña incorrectos.'
      case 'auth/too-many-requests':
        return 'Demasiados intentos. Espera un momento y vuelve a intentarlo.'
      default:
        return 'No se pudo iniciar sesión.'
    }
  }
  if (err instanceof Error) {
    return err.message
  }
  return 'No se pudo iniciar sesión.'
}

async function onSubmit(): Promise<void> {
  if (!firebaseConfigured.value || submitting.value) {
    return
  }
  submitting.value = true
  errorMessage.value = null
  try {
    await signInAdminWithEmail(email.value, password.value)
    const redirect =
      typeof route.query.redirect === 'string' && route.query.redirect.startsWith('/admin')
        ? route.query.redirect
        : '/admin/moderation'
    await router.replace(redirect)
  } catch (err) {
    errorMessage.value = mapAuthError(err)
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <main
    class="flex flex-1 items-center justify-center px-4 text-slate-100 md:px-8 lg:px-12"
  >
    <section
      class="w-full max-w-md rounded-xl border border-slate-800 bg-slate-900 p-6 shadow-lg sm:p-8"
    >
      <h1 class="text-xl font-semibold text-white">Administración</h1>
      <p class="mt-2 text-sm text-slate-400">
        Inicia sesión con tu cuenta Firebase (email y contraseña) para moderar envíos.
      </p>

      <p v-if="!firebaseConfigured" class="mt-4 text-sm text-amber-300" role="alert">
        Configura las variables <code class="text-xs">VITE_FIREBASE_*</code> en el entorno de build.
      </p>

      <p v-else-if="queryNotice" class="mt-4 text-sm text-amber-300" role="status">
        {{ queryNotice }}
      </p>

      <form class="mt-6 space-y-4" @submit.prevent="onSubmit">
        <label class="block text-sm">
          <span class="text-slate-300">Correo</span>
          <input
            v-model="email"
            type="email"
            autocomplete="username"
            required
            class="mt-1 w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-white"
          />
        </label>
        <label class="block text-sm">
          <span class="text-slate-300">Contraseña</span>
          <input
            v-model="password"
            type="password"
            autocomplete="current-password"
            required
            class="mt-1 w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-white"
          />
        </label>

        <p v-if="errorMessage" class="text-sm text-red-300" role="alert">{{ errorMessage }}</p>

        <button
          type="submit"
          class="w-full rounded-lg bg-canalla-amarillo px-4 py-2.5 text-sm font-semibold text-canalla-azul hover:bg-canalla-amarillo-hover disabled:opacity-50"
          :disabled="!firebaseConfigured || submitting"
        >
          {{ submitting ? 'Entrando…' : 'Iniciar sesión' }}
        </button>
      </form>
    </section>
  </main>
</template>
