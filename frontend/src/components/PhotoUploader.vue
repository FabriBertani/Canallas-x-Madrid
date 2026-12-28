<script setup lang="ts">
import { onUnmounted, ref, watch } from 'vue'
import {
  FILE_INPUT_ACCEPT,
  validateImageFile,
} from '../types/upload'

const emit = defineEmits<{
  'update:file': [file: File | null]
  'update:previewUrl': [url: string | null]
  'update:error': [message: string | null]
}>()

const selectedFile = ref<File | null>(null)
const previewUrl = ref<string | null>(null)
const validationMessage = ref<string | null>(null)
const inputKey = ref(0)
const chooserOpen = ref(false)
const galleryInput = ref<HTMLInputElement | null>(null)
const cameraInput = ref<HTMLInputElement | null>(null)

/** Android Chrome cannot offer camera and gallery from one file input. */
const androidDevice = /Android/i.test(navigator.userAgent)
const galleryAccept = androidDevice ? 'image/*' : FILE_INPUT_ACCEPT

let previousBodyOverflow = ''

function revokePreview(): void {
  if (previewUrl.value) {
    URL.revokeObjectURL(previewUrl.value)
    previewUrl.value = null
  }
}

function clearSelection(): void {
  revokePreview()
  selectedFile.value = null
  validationMessage.value = null
  inputKey.value += 1
  emit('update:file', null)
  emit('update:previewUrl', null)
  emit('update:error', null)
}

function applyFile(file: File | null): void {
  revokePreview()
  selectedFile.value = null
  validationMessage.value = null

  if (!file) {
    emit('update:file', null)
    emit('update:previewUrl', null)
    emit('update:error', null)
    return
  }

  const rejection = validateImageFile(file)
  if (rejection) {
    validationMessage.value = rejection
    emit('update:file', null)
    emit('update:previewUrl', null)
    emit('update:error', rejection)
    return
  }

  selectedFile.value = file
  previewUrl.value = URL.createObjectURL(file)
  emit('update:file', file)
  emit('update:previewUrl', previewUrl.value)
  emit('update:error', null)
}

function onInputChange(event: Event): void {
  const input = event.target as HTMLInputElement
  const selected = input.files ? Array.from(input.files) : []
  input.value = ''

  if (selected.length > 1) {
    revokePreview()
    selectedFile.value = null
    validationMessage.value = 'Selecciona una sola foto.'
    inputKey.value += 1
    emit('update:file', null)
    emit('update:previewUrl', null)
    emit('update:error', validationMessage.value)
    return
  }

  applyFile(selected[0] ?? null)
}

function lockScroll(): void {
  previousBodyOverflow = document.body.style.overflow
  document.body.style.overflow = 'hidden'
}

function unlockScroll(): void {
  document.body.style.overflow = previousBodyOverflow
}

function closeChooser(): void {
  chooserOpen.value = false
}

function onPickPhoto(): void {
  if (androidDevice) {
    chooserOpen.value = true
    return
  }
  galleryInput.value?.click()
}

function chooseCamera(): void {
  chooserOpen.value = false
  cameraInput.value?.click()
}

function chooseGallery(): void {
  chooserOpen.value = false
  galleryInput.value?.click()
}

function onChooserKeydown(event: KeyboardEvent): void {
  if (event.key === 'Escape') {
    closeChooser()
  }
}

watch(chooserOpen, (open) => {
  if (open) {
    lockScroll()
    window.addEventListener('keydown', onChooserKeydown)
    return
  }
  unlockScroll()
  window.removeEventListener('keydown', onChooserKeydown)
})

watch(selectedFile, (file) => {
  if (!file) {
    revokePreview()
  }
})

onUnmounted(() => {
  revokePreview()
  if (chooserOpen.value) {
    unlockScroll()
  }
  window.removeEventListener('keydown', onChooserKeydown)
})

defineExpose({ clearSelection })
</script>

<template>
  <section class="space-y-4 rounded-xl border border-slate-800 bg-slate-900/50 p-4">
    <div>
      <h2 class="text-lg font-medium text-white">Fotografía</h2>
      <p class="mt-1 text-sm text-slate-400">JPEG, PNG o WebP. Menos de 5 MB.</p>
    </div>

    <button
      type="button"
      class="rounded-lg bg-canalla-amarillo px-4 py-2.5 text-sm font-semibold text-canalla-azul hover:bg-canalla-amarillo-hover"
      data-testid="pick-photo"
      @click="onPickPhoto"
    >
      Elegir foto
    </button>

    <!--
      Kept off-screen, not display:none, so a tap can open the picker.
      Android uses image/* so Chrome offers a real camera or gallery.
      Other devices use the MIME list and no capture: WebKit shows its sheet,
      and desktop browsers open the file picker only.
    -->
    <input
      ref="galleryInput"
      :key="`gallery-${inputKey}`"
      type="file"
      class="sr-only"
      tabindex="-1"
      :accept="galleryAccept"
      data-testid="gallery-input"
      @change="onInputChange"
    />
    <input
      v-if="androidDevice"
      ref="cameraInput"
      :key="`camera-${inputKey}`"
      type="file"
      class="sr-only"
      tabindex="-1"
      accept="image/*"
      capture="environment"
      data-testid="camera-input"
      @change="onInputChange"
    />

    <p v-if="validationMessage" class="text-sm text-red-300" role="alert">
      {{ validationMessage }}
    </p>

    <div
      v-if="previewUrl"
      class="overflow-hidden rounded-lg border border-slate-700 bg-slate-950"
    >
      <img
        :src="previewUrl"
        alt="Vista previa de la fotografía seleccionada"
        class="max-h-72 w-full object-contain"
      />
    </div>

    <button
      v-if="selectedFile"
      type="button"
      class="text-sm text-slate-400 underline-offset-2 hover:text-white hover:underline"
      @click="clearSelection"
    >
      Quitar foto
    </button>
  </section>

  <Teleport to="body">
    <div
      v-if="chooserOpen"
      class="fixed inset-0 z-[2000] flex items-end justify-center bg-black/70 p-3 sm:items-center"
      role="dialog"
      aria-modal="true"
      aria-labelledby="photo-source-title"
      data-testid="photo-source-chooser"
      @click.self="closeChooser"
    >
      <div class="w-full max-w-sm rounded-xl bg-slate-900 p-4 shadow-2xl">
        <h3 id="photo-source-title" class="text-lg font-medium text-white">Elegir una foto</h3>
        <p class="mt-1 text-sm text-slate-400">¿Querés usar la cámara o la galería?</p>
        <div class="mt-4 flex flex-col gap-2">
          <button
            type="button"
            class="rounded-lg bg-canalla-amarillo px-4 py-2.5 text-sm font-semibold text-canalla-azul hover:bg-canalla-amarillo-hover"
            data-testid="choose-camera"
            @click="chooseCamera"
          >
            Cámara
          </button>
          <button
            type="button"
            class="rounded-lg border border-slate-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-slate-800"
            data-testid="choose-gallery"
            @click="chooseGallery"
          >
            Galería
          </button>
          <button
            type="button"
            class="px-4 py-2 text-sm text-slate-400 hover:text-white"
            data-testid="cancel-photo-source"
            @click="closeChooser"
          >
            Cancelar
          </button>
        </div>
      </div>
    </div>
  </Teleport>
</template>
