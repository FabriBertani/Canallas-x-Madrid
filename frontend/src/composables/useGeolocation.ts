import { ref } from 'vue'
import {
  GeolocationRequestError,
  getCurrentWgs84Position,
  type GeolocationFailureCode,
} from '../services/geolocation'
import type { Wgs84Coordinates } from '../types/upload'

export interface GeolocationErrorState {
  code: GeolocationFailureCode
  message: string
}

export function useGeolocation() {
  const loading = ref(false)
  const error = ref<GeolocationErrorState | null>(null)
  const coordinates = ref<Wgs84Coordinates | null>(null)

  async function requestLocation(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      const next = await getCurrentWgs84Position()
      coordinates.value = next
    } catch (err) {
      const mapped =
        err instanceof GeolocationRequestError
          ? err
          : new GeolocationRequestError('unknown', 'No se pudo obtener la ubicación.')
      error.value = { code: mapped.code, message: mapped.message }
      // Keep any prior coordinates (e.g. manual selection); do not clear on failure.
    } finally {
      loading.value = false
    }
  }

  return {
    loading,
    error,
    coordinates,
    requestLocation,
  }
}
