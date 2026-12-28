import type { Wgs84Coordinates } from '../types/upload'

export type GeolocationFailureCode =
  | 'unsupported'
  | 'permission_denied'
  | 'position_unavailable'
  | 'timeout'
  | 'unknown'

export class GeolocationRequestError extends Error {
  readonly code: GeolocationFailureCode

  constructor(code: GeolocationFailureCode, message: string) {
    super(message)
    this.name = 'GeolocationRequestError'
    this.code = code
  }
}

const GEO_OPTIONS: PositionOptions = {
  enableHighAccuracy: true,
  timeout: 15_000,
  maximumAge: 30_000,
}

function mapPositionError(error: GeolocationPositionError): GeolocationRequestError {
  switch (error.code) {
    case error.PERMISSION_DENIED:
      return new GeolocationRequestError(
        'permission_denied',
        'Permiso de ubicación denegado.',
      )
    case error.POSITION_UNAVAILABLE:
      return new GeolocationRequestError(
        'position_unavailable',
        'No se pudo obtener la ubicación.',
      )
    case error.TIMEOUT:
      return new GeolocationRequestError('timeout', 'Tiempo de espera agotado al ubicarte.')
    default:
      return new GeolocationRequestError('unknown', error.message || 'Error de geolocalización.')
  }
}

export function getCurrentWgs84Position(): Promise<Wgs84Coordinates> {
  if (typeof navigator === 'undefined' || !navigator.geolocation) {
    return Promise.reject(
      new GeolocationRequestError(
        'unsupported',
        'Tu navegador no admite geolocalización.',
      ),
    )
  }

  return new Promise((resolve, reject) => {
    navigator.geolocation.getCurrentPosition(
      (position) => {
        resolve({
          latitude: position.coords.latitude,
          longitude: position.coords.longitude,
        })
      },
      (error) => {
        reject(mapPositionError(error))
      },
      GEO_OPTIONS,
    )
  })
}
