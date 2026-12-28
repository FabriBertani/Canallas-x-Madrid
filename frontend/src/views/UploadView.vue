<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import ManualLocationPicker from '../components/ManualLocationPicker.vue'
import PhotoUploader from '../components/PhotoUploader.vue'
import { useGeolocation } from '../composables/useGeolocation'
import { ApiProblemError, buildStickerUploadFormData, uploadSticker } from '../services/api'
import { executeRecaptcha } from '../services/recaptcha'
import {
  isValidWgs84Coordinates,
  RECAPTCHA_UPLOAD_ACTION,
  type UploadSubmissionState,
  type Wgs84Coordinates,
} from '../types/upload'

const selectedFile = ref<File | null>(null)
const photoError = ref<string | null>(null)
const uploadCoordinates = ref<Wgs84Coordinates | null>(null)

const { loading: geoLoading, error: geoError, coordinates: geoCoordinates, requestLocation } =
  useGeolocation()

const submissionState = ref<UploadSubmissionState>('idle')
const uploadError = ref<string | null>(null)
const pendingStickerId = ref<string | null>(null)
const uploading = ref(false)

const canSubmit = computed(
  () =>
    Boolean(selectedFile.value) &&
    isValidWgs84Coordinates(uploadCoordinates.value) &&
    !uploading.value &&
    submissionState.value !== 'success',
)

watch(geoCoordinates, (coords) => {
  if (coords && isValidWgs84Coordinates(coords)) {
    uploadCoordinates.value = coords
  }
})

async function onUseMyLocation(): Promise<void> {
  await requestLocation()
}

async function submitUpload(): Promise<void> {
  if (!canSubmit.value || !selectedFile.value || !uploadCoordinates.value || uploading.value) {
    return
  }

  uploading.value = true
  uploadError.value = null
  submissionState.value = 'uploading'
  pendingStickerId.value = null

  try {
    const recaptchaToken = await executeRecaptcha(RECAPTCHA_UPLOAD_ACTION)
    const formData = buildStickerUploadFormData({
      recaptchaToken,
      latitude: uploadCoordinates.value.latitude,
      longitude: uploadCoordinates.value.longitude,
      image: selectedFile.value,
    })

    const response = await uploadSticker(formData)
    pendingStickerId.value = response.id
    submissionState.value = 'success'
  } catch (err) {
    submissionState.value = 'error'
    if (err instanceof ApiProblemError) {
      uploadError.value = err.message
    } else if (err instanceof Error) {
      uploadError.value = err.message
    } else {
      uploadError.value = 'No se pudo enviar la foto.'
    }
  } finally {
    uploading.value = false
  }
}

function retryUpload(): void {
  uploadError.value = null
  submissionState.value = 'idle'
  void submitUpload()
}
</script>

<template>
  <section class="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-6 px-4 py-8 md:px-0">
    <header>
      <h1 class="text-2xl text-center font-semibold text-white">Subir una canallada</h1>
      <h3 class="text-2xl text-center text-canalla-amarillo/90">Acá podés subir la foto del sticker canalla que encontraste o acabas de pegar.</h3>
      <p class="mt-2 text-slate-400">
        La foto quedará en revisión. No aparecerá en el mapa público hasta que un administrador la
        apruebe.
      </p>
    </header>

    <PhotoUploader @update:file="selectedFile = $event" @update:error="photoError = $event" />

    <section class="space-y-4 rounded-xl border border-slate-800 bg-slate-900/50 p-4">
      <div class="flex flex-wrap items-center gap-3">
        <h2 class="text-lg font-medium text-white">Ubicación</h2>
        <button
          type="button"
          class="rounded-md bg-slate-800 px-3 py-1.5 text-sm text-white hover:bg-slate-700 disabled:opacity-50"
          :disabled="geoLoading"
          @click="onUseMyLocation"
        >
          {{ geoLoading ? 'Obteniendo ubicación…' : 'Usar mi ubicación' }}
        </button>
      </div>

      <p v-if="geoError" class="text-sm text-amber-300" role="status">
        {{ geoError.message }} Puedes elegir la ubicación en el mapa.
      </p>

      <ManualLocationPicker v-model="uploadCoordinates" />
    </section>

    <div class="flex flex-col gap-3">
      <button
        type="button"
        class="rounded-lg bg-canalla-amarillo px-4 py-3 text-sm font-semibold text-canalla-azul hover:bg-canalla-amarillo-hover disabled:cursor-not-allowed disabled:opacity-50"
        :disabled="!canSubmit"
        @click="submitUpload"
      >
        {{
          uploading
            ? 'Enviando…'
            : submissionState === 'success'
              ? 'Enviado'
              : 'Enviar para moderación'
        }}
      </button>

      <p v-if="photoError" class="text-sm text-red-300">{{ photoError }}</p>

      <div
        v-if="submissionState === 'success' && pendingStickerId"
        class="rounded-lg border border-canalla-amarillo/40 bg-canalla-azul/60 p-4 text-sm text-canalla-amarillo"
        role="status"
      >
        Enviado correctamente. ID <strong>{{ pendingStickerId }}</strong> — estado
        <strong>pendiente</strong>. Gracias; revisaremos la foto pronto.
      </div>

      <div v-if="submissionState === 'error' && uploadError" class="space-y-2" role="alert">
        <p class="text-sm text-red-300">{{ uploadError }}</p>
        <button
          type="button"
          class="text-sm font-medium text-canalla-amarillo underline-offset-2 hover:underline"
          :disabled="!canSubmit || uploading"
          @click="retryUpload"
        >
          Reintentar envío (nuevo CAPTCHA)
        </button>
      </div>
    </div>
  </section>
</template>
