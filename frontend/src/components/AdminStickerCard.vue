<script setup lang="ts">
import { onUnmounted, ref, watch } from 'vue'
import { ApiProblemError, fetchAuthedImageObjectUrl } from '../services/api'
import type { AdminStickerItem } from '../types/sticker'

const props = defineProps<{
  sticker: AdminStickerItem
  accessToken: string
  busy: boolean
}>()

const emit = defineEmits<{
  approve: [id: string]
  reject: [id: string]
  delete: [id: string]
}>()

const previewUrl = ref<string | null>(null)
const imageError = ref<string | null>(null)
const imageLoading = ref(false)

let activeLoad: AbortController | null = null

function revokePreview(): void {
  if (previewUrl.value) {
    URL.revokeObjectURL(previewUrl.value)
    previewUrl.value = null
  }
}

async function loadPreview(): Promise<void> {
  activeLoad?.abort()
  revokePreview()
  imageError.value = null

  if (!props.sticker.imageAvailable || !props.sticker.imagePath) {
    return
  }

  const controller = new AbortController()
  activeLoad = controller
  imageLoading.value = true

  try {
    previewUrl.value = await fetchAuthedImageObjectUrl(props.sticker.imagePath, {
      accessToken: props.accessToken,
      signal: controller.signal,
    })
  } catch (err) {
    if (controller.signal.aborted) {
      return
    }
    imageError.value =
      err instanceof ApiProblemError ? err.message : 'No se pudo cargar la vista previa.'
  } finally {
    if (activeLoad === controller) {
      imageLoading.value = false
    }
  }
}

watch(
  () => [props.sticker.id, props.sticker.imagePath, props.accessToken] as const,
  () => {
    void loadPreview()
  },
  { immediate: true },
)

onUnmounted(() => {
  activeLoad?.abort()
  revokePreview()
})

function formatUtc(iso: string): string {
  return new Date(iso).toLocaleString()
}
</script>

<template>
  <article class="rounded-xl border border-slate-800 bg-slate-900/60 p-4">
    <div class="flex flex-col gap-4 md:flex-row">
      <div
        class="flex h-48 w-full shrink-0 items-center justify-center rounded-lg border border-slate-800 bg-slate-950 md:w-56"
      >
        <p v-if="imageLoading" class="text-sm text-slate-400">Cargando imagen…</p>
        <p v-else-if="imageError" class="px-2 text-center text-sm text-red-300">{{ imageError }}</p>
        <p v-else-if="!sticker.imageAvailable" class="text-sm text-slate-500">Imagen no disponible</p>
        <img
          v-else-if="previewUrl"
          :src="previewUrl"
          :alt="`Vista previa ${sticker.id}`"
          class="max-h-full w-full object-contain"
        />
      </div>

      <div class="flex min-w-0 flex-1 flex-col gap-3">
        <div>
          <h2 class="font-mono text-sm text-canalla-amarillo">{{ sticker.id }}</h2>
          <p class="mt-1 text-sm text-slate-300">
            {{ sticker.latitude.toFixed(5) }}, {{ sticker.longitude.toFixed(5) }}
          </p>
          <p class="mt-1 text-xs text-slate-500">Enviado {{ formatUtc(sticker.createdAtUtc) }}</p>
        </div>

        <div class="flex flex-wrap gap-2">
          <button
            type="button"
            class="rounded-md bg-canalla-amarillo px-3 py-1.5 text-sm font-medium text-canalla-azul hover:bg-canalla-amarillo-hover disabled:opacity-50"
            :disabled="busy"
            @click="emit('approve', sticker.id)"
          >
            Aprobar
          </button>
          <button
            type="button"
            class="rounded-md bg-amber-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-amber-500 disabled:opacity-50"
            :disabled="busy"
            @click="emit('reject', sticker.id)"
          >
            Rechazar
          </button>
          <button
            type="button"
            class="rounded-md bg-red-700 px-3 py-1.5 text-sm font-medium text-white hover:bg-red-600 disabled:opacity-50"
            :disabled="busy"
            @click="emit('delete', sticker.id)"
          >
            Eliminar
          </button>
        </div>
      </div>
    </div>
  </article>
</template>
