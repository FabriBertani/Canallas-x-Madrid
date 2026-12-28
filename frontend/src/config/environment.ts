function requireNonEmpty(name: string, value: unknown): string {
  if (typeof value !== 'string' || !value.trim()) {
    throw new Error(`Missing required environment variable: ${name}`)
  }
  return value.trim()
}

function normalizeBaseUrl(url: string): string {
  return url.replace(/\/+$/, '')
}

const defaultTileTemplate = 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png'
const defaultAttribution =
  '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'

function optionalNonEmpty(value: unknown): string | null {
  if (typeof value !== 'string' || !value.trim() || value.trim() === 'REPLACE_ME') {
    return null
  }
  return value.trim()
}

export interface FirebaseClientConfig {
  apiKey: string
  authDomain: string
  projectId: string
  appId: string
}

export function getFirebaseClientConfig(): FirebaseClientConfig | null {
  const apiKey = optionalNonEmpty(import.meta.env.VITE_FIREBASE_API_KEY)
  const authDomain = optionalNonEmpty(import.meta.env.VITE_FIREBASE_AUTH_DOMAIN)
  const projectId = optionalNonEmpty(import.meta.env.VITE_FIREBASE_PROJECT_ID)
  const appId = optionalNonEmpty(import.meta.env.VITE_FIREBASE_APP_ID)
  if (!apiKey || !authDomain || !projectId || !appId) {
    return null
  }
  return { apiKey, authDomain, projectId, appId }
}

export const environment = {
  apiBaseUrl: normalizeBaseUrl(requireNonEmpty('VITE_API_BASE_URL', import.meta.env.VITE_API_BASE_URL)),
  mapTileUrlTemplate:
    (import.meta.env.VITE_MAP_TILE_URL_TEMPLATE?.trim() || defaultTileTemplate),
  mapTileAttribution:
    (import.meta.env.VITE_MAP_TILE_ATTRIBUTION?.trim() || defaultAttribution),
  recaptchaSiteKey: optionalNonEmpty(import.meta.env.VITE_RECAPTCHA_SITE_KEY),
  get firebase() {
    return getFirebaseClientConfig()
  },
} as const
