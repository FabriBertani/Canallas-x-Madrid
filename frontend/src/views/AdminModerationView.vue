<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import AdminStickerCard from '../components/AdminStickerCard.vue'
import {
  ApiProblemError,
  approveSticker,
  deleteSticker,
  getAdminStickers,
  rejectSticker,
} from '../services/api'
import { getAdminIdToken, signOutAdmin } from '../services/auth'
import type { AdminStickerItem } from '../types/sticker'

const router = useRouter()
const route = useRoute()

const items = ref<AdminStickerItem[]>([])
const nextCursor = ref<string | null>(null)
const loading = ref(false)
const loadingMore = ref(false)
const listError = ref<string | null>(null)
const actionError = ref<string | null>(null)
const actionNotice = ref<string | null>(null)
const busyStickerId = ref<string | null>(null)
const accessToken = ref<string | null>(null)

const hasMore = computed(() => Boolean(nextCursor.value))
const isBusy = computed(() => busyStickerId.value !== null)

function isAuthFailure(err: unknown): err is ApiProblemError {
  return err instanceof ApiProblemError && (err.status === 401 || err.status === 403)
}

async function leaveAfterAuthFailure(): Promise<void> {
  await signOutAdmin()
  await router.replace({ name: 'admin-login' })
}

async function refreshToken(): Promise<string | null> {
  const token = await getAdminIdToken(true)
  accessToken.value = token
  return token
}

async function loadQueue(reset: boolean): Promise<void> {
  const token = await refreshToken()
  if (!token) {
    listError.value = 'Sesión no válida.'
    await router.replace({ name: 'admin-login' })
    return
  }

  if (reset) {
    loading.value = true
    listError.value = null
    items.value = []
    nextCursor.value = null
  } else {
    loadingMore.value = true
  }

  try {
    const page = await getAdminStickers('pending', reset ? null : nextCursor.value, {
      accessToken: token,
    })
    if (reset) {
      items.value = page.items
    } else {
      items.value = [...items.value, ...page.items]
    }
    nextCursor.value = page.nextCursor
  } catch (err) {
    if (isAuthFailure(err)) {
      await leaveAfterAuthFailure()
      return
    }
    listError.value =
      err instanceof ApiProblemError ? err.message : 'No se pudo cargar la cola de moderación.'
  } finally {
    loading.value = false
    loadingMore.value = false
  }
}

function removeFromQueue(id: string): void {
  items.value = items.value.filter((item) => item.id !== id)
}

function describeCleanupPending(status: string): string {
  if (status === 'pending') {
    return 'Acción registrada. La limpieza de la imagen sigue en cola (HTTP 202).'
  }
  return 'Acción completada.'
}

async function onApprove(id: string): Promise<void> {
  await runAction(id, async (token) => {
    const result = await approveSticker(id, { accessToken: token })
    actionNotice.value = `Aprobado (${result.status}).`
    removeFromQueue(id)
  })
}

async function onReject(id: string): Promise<void> {
  await runAction(id, async (token) => {
    const result = await rejectSticker(id, { accessToken: token })
    actionNotice.value = describeCleanupPending(result.imageCleanupStatus)
    removeFromQueue(id)
  })
}

async function onDelete(id: string): Promise<void> {
  if (!globalThis.confirm('¿Eliminar esta canalla de forma permanente?')) {
    return
  }
  await runAction(id, async (token) => {
    const result = await deleteSticker(id, { accessToken: token })
    if (result.kind === 'no-content') {
      actionNotice.value = 'Eliminado. Imagen borrada.'
    } else {
      actionNotice.value = describeCleanupPending(result.body.imageCleanupStatus)
    }
    removeFromQueue(id)
  })
}

async function runAction(
  id: string,
  action: (token: string) => Promise<void>,
): Promise<void> {
  if (busyStickerId.value) {
    return
  }
  busyStickerId.value = id
  actionError.value = null
  actionNotice.value = null
  try {
    const token = await refreshToken()
    if (!token) {
      throw new Error('Sesión expirada.')
    }
    await action(token)
    await loadQueue(true)
  } catch (err) {
    if (isAuthFailure(err)) {
      await leaveAfterAuthFailure()
      return
    }
    actionError.value =
      err instanceof ApiProblemError
        ? err.message
        : err instanceof Error
          ? err.message
          : 'La acción falló.'
  } finally {
    busyStickerId.value = null
  }
}

async function signOut(): Promise<void> {
  await signOutAdmin()
  await router.replace({ name: 'admin-login' })
}

onMounted(() => {
  void loadQueue(true)
})

watch(
  () => route.name,
  (name) => {
    if (name === 'admin-moderation') {
      void loadQueue(true)
    }
  },
)
</script>

<template>
  <main class="flex-1 px-4 py-8 text-slate-100 md:px-8 lg:px-12">
    <div class="mx-auto max-w-4xl space-y-6">
      <header class="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 class="text-2xl font-semibold text-white">Cola de moderación</h1>
          <p class="mt-2 text-sm text-slate-400">Pendientes de revisión (imágenes vía API privada).</p>
        </div>
        <button
          type="button"
          class="rounded-md border border-slate-700 px-3 py-1.5 text-sm text-slate-200 hover:bg-slate-800"
          @click="signOut"
        >
          Cerrar sesión
        </button>
      </header>

      <p v-if="actionNotice" class="rounded-lg border border-canalla-amarillo/40 bg-canalla-azul/60 px-3 py-2 text-sm text-canalla-amarillo">
        {{ actionNotice }}
      </p>
      <p v-if="actionError" class="rounded-lg border border-red-800/60 bg-red-950/40 px-3 py-2 text-sm text-red-200" role="alert">
        {{ actionError }}
      </p>

      <p v-if="loading" class="text-slate-400">Cargando cola…</p>
      <p v-else-if="listError" class="text-red-300" role="alert">{{ listError }}</p>
      <p v-else-if="items.length === 0" class="text-slate-400">No hay stickers pendientes.</p>

      <ul v-else class="space-y-4">
        <li v-for="sticker in items" :key="sticker.id">
          <AdminStickerCard
            v-if="accessToken"
            :sticker="sticker"
            :access-token="accessToken"
            :busy="isBusy"
            @approve="onApprove"
            @reject="onReject"
            @delete="onDelete"
          />
        </li>
      </ul>

      <button
        v-if="hasMore && !loading"
        type="button"
        class="rounded-lg border border-slate-700 px-4 py-2 text-sm text-white hover:bg-slate-800 disabled:opacity-50"
        :disabled="loadingMore"
        @click="loadQueue(false)"
      >
        {{ loadingMore ? 'Cargando…' : 'Cargar más' }}
      </button>
    </div>
  </main>
</template>
