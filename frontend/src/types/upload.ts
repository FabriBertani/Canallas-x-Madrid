import type { StickerModerationStatus } from './sticker'

export const ALLOWED_IMAGE_MIME_TYPES = [
  'image/jpeg',
  'image/png',
  'image/webp',
] as const

export type AllowedImageMimeType = (typeof ALLOWED_IMAGE_MIME_TYPES)[number]

/** Reject files whose size is greater than or equal to this value (see decisions). */
export const MAX_IMAGE_BYTES = 5_000_000

export const FILE_INPUT_ACCEPT = ALLOWED_IMAGE_MIME_TYPES.join(',')

export const RECAPTCHA_UPLOAD_ACTION = 'sticker_upload' as const

export interface UploadStickerResponse {
  id: string
  status: StickerModerationStatus
}

export interface Wgs84Coordinates {
  latitude: number
  longitude: number
}

export interface StickerUploadFields {
  recaptchaToken: string
  latitude: number
  longitude: number
  image: File
}

export type UploadSubmissionState = 'idle' | 'uploading' | 'success' | 'error'

export function isValidWgs84Coordinates(value: unknown): value is Wgs84Coordinates {
  if (!value || typeof value !== 'object') {
    return false
  }
  const { latitude, longitude } = value as Wgs84Coordinates
  return (
    Number.isFinite(latitude) &&
    Number.isFinite(longitude) &&
    latitude >= -90 &&
    latitude <= 90 &&
    longitude >= -180 &&
    longitude <= 180
  )
}

export function validateImageFile(file: File): string | null {
  if (file.size <= 0) {
    return 'El archivo está vacío.'
  }
  if (file.size >= MAX_IMAGE_BYTES) {
    return 'La imagen debe pesar menos de 5 MB.'
  }
  if (!ALLOWED_IMAGE_MIME_TYPES.includes(file.type as AllowedImageMimeType)) {
    return 'Formato no permitido. Usa JPEG, PNG o WebP.'
  }
  return null
}
