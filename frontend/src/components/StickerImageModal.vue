<script setup lang="ts">
import { onUnmounted, ref, watch } from 'vue'
import { getStickerImageObjectUrl } from '../services/stickerImageCache'

const props = defineProps<{
  open: boolean
  stickerId: string | null
  imagePath: string | null
}>()

const emit = defineEmits<{
  close: []
}>()

const loading = ref(false)
const error = ref<string | null>(null)
const objectUrl = ref<string | null>(null)

let activeRequest: AbortController | null = null
let previousBodyOverflow = ''

function lockScroll(): void {
  previousBodyOverflow = document.body.style.overflow
  document.body.style.overflow = 'hidden'
}

function unlockScroll(): void {
  document.body.style.overflow = previousBodyOverflow
}

async function loadImage(): Promise<void> {
  activeRequest?.abort()
  error.value = null
  objectUrl.value = null

  if (!props.open || !props.imagePath) {
    loading.value = false
    return
  }

  const controller = new AbortController()
  activeRequest = controller
  loading.value = true

  try {
    const url = await getStickerImageObjectUrl(props.imagePath, controller.signal)
    if (controller.signal.aborted) {
      return
    }
    objectUrl.value = url
  } catch (err) {
    if (controller.signal.aborted || (err instanceof DOMException && err.name === 'AbortError')) {
      return
    }
    error.value = err instanceof Error ? err.message : 'Error al cargar la imagen.'
  } finally {
    if (activeRequest === controller) {
      loading.value = false
    }
  }
}

function close(): void {
  emit('close')
}

function onBackdropClick(): void {
  close()
}

function onKeydown(event: KeyboardEvent): void {
  if (event.key === 'Escape' && props.open) {
    close()
  }
}

watch(
  () => [props.open, props.stickerId, props.imagePath] as const,
  ([open]) => {
    if (open) {
      lockScroll()
      void loadImage()
      window.addEventListener('keydown', onKeydown)
    } else {
      window.removeEventListener('keydown', onKeydown)
      unlockScroll()
      activeRequest?.abort()
      objectUrl.value = null
      loading.value = false
      error.value = null
    }
  },
  { immediate: true },
)

onUnmounted(() => {
  window.removeEventListener('keydown', onKeydown)
  unlockScroll()
  activeRequest?.abort()
  objectUrl.value = null
})
</script>

<template>
  <Teleport to="body">
    <div
      v-if="open"
      class="fixed inset-0 z-[2000] flex items-end justify-center bg-black/70 p-3 sm:items-center sm:p-4"
      role="dialog"
      aria-modal="true"
      :aria-label="stickerId ? `Fotografía ${stickerId}` : 'Fotografía'"
      @click.self="onBackdropClick"
    >
      <div
        class="relative max-h-[92dvh] w-full max-w-4xl overflow-hidden rounded-t-xl bg-slate-900 shadow-2xl sm:max-h-[min(90dvh,900px)] sm:rounded-xl"
      >
        <button
          type="button"
          class="absolute right-3 top-3 z-10 rounded-full bg-slate-800/90 px-3 py-1 text-sm text-white hover:bg-slate-700"
          aria-label="Cerrar"
          @click="close"
        >
          Cerrar
        </button>
        <div class="flex min-h-[240px] items-center justify-center p-6 pt-12">
          <p v-if="loading" class="text-slate-300">Cargando imagen…</p>
          <p v-else-if="error" class="text-center text-red-300">{{ error }}</p>
          <img
            v-else-if="objectUrl"
            :src="objectUrl"
            :alt="`Canalla ${stickerId ?? ''}`"
            class="max-h-[min(80vh,820px)] w-full object-contain"
          />
        </div>
      </div>
    </div>
  </Teleport>
</template>
