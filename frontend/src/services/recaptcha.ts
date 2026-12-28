import { environment } from '../config/environment'
import { RECAPTCHA_UPLOAD_ACTION } from '../types/upload'

declare global {
  interface Window {
    grecaptcha?: {
      ready: (callback: () => void) => void
      execute: (siteKey: string, options: { action: string }) => Promise<string>
    }
  }
}

export class RecaptchaError extends Error {
  constructor(message: string) {
    super(message)
    this.name = 'RecaptchaError'
  }
}

/** Visible for unit tests (poll interval / timeout behavior). */
export const GRECAPTCHA_WAIT_MS = 10_000
const GRECAPTCHA_POLL_MS = 50

let scriptPromise: Promise<void> | null = null

function getSiteKey(): string {
  const key = environment.recaptchaSiteKey
  if (!key) {
    throw new RecaptchaError('Falta la clave pública de reCAPTCHA en la configuración.')
  }
  return key
}

function isGrecaptchaReady(): boolean {
  return typeof window.grecaptcha?.execute === 'function'
}

function recaptchaScriptSrc(siteKey: string): string {
  return `https://www.google.com/recaptcha/api.js?render=${encodeURIComponent(siteKey)}`
}

function existingScriptSiteKeyMismatch(existing: HTMLScriptElement, siteKey: string): boolean {
  if (!existing.src) {
    return false
  }
  try {
    const url = new URL(existing.src, window.location.href)
    return url.searchParams.get('render') !== siteKey
  } catch {
    return true
  }
}

/** Browsers expose load state on scripts; DOM typings omit these fields. */
type ScriptWithLoadState = HTMLScriptElement & {
  complete?: boolean
  readyState?: string
}

function scriptAlreadyLoaded(script: HTMLScriptElement): boolean {
  const el = script as ScriptWithLoadState
  return Boolean(
    el.complete || el.readyState === 'complete' || el.readyState === 'loaded',
  )
}

export function waitForGrecaptcha(timeoutMs: number = GRECAPTCHA_WAIT_MS): Promise<void> {
  if (isGrecaptchaReady()) {
    return Promise.resolve()
  }

  return new Promise((resolve, reject) => {
    const deadline = Date.now() + timeoutMs

    const tick = (): void => {
      if (isGrecaptchaReady()) {
        resolve()
        return
      }
      if (Date.now() >= deadline) {
        reject(new RecaptchaError('reCAPTCHA no está disponible.'))
        return
      }
      window.setTimeout(tick, GRECAPTCHA_POLL_MS)
    }

    tick()
  })
}

function loadRecaptchaScript(siteKey: string): Promise<void> {
  if (isGrecaptchaReady()) {
    return Promise.resolve()
  }

  if (scriptPromise) {
    return scriptPromise
  }

  scriptPromise = new Promise<void>((resolve, reject) => {
    const onScriptReady = (): void => {
      void waitForGrecaptcha()
        .then(() => resolve())
        .catch((err) => {
          scriptPromise = null
          reject(err)
        })
    }

    const onScriptError = (): void => {
      scriptPromise = null
      reject(new RecaptchaError('No se pudo cargar reCAPTCHA.'))
    }

    let existing = document.querySelector<HTMLScriptElement>('script[data-canallas-recaptcha]')
    if (existing && existingScriptSiteKeyMismatch(existing, siteKey)) {
      existing.remove()
      existing = null
    }

    if (existing) {
      if (scriptAlreadyLoaded(existing)) {
        onScriptReady()
        return
      }
      existing.addEventListener('load', onScriptReady, { once: true })
      existing.addEventListener('error', onScriptError, { once: true })
      return
    }

    const script = document.createElement('script')
    script.src = recaptchaScriptSrc(siteKey)
    script.async = true
    script.defer = true
    script.dataset.canallasRecaptcha = 'true'
    script.onload = onScriptReady
    script.onerror = onScriptError
    document.head.appendChild(script)
  })

  return scriptPromise
}

export async function executeRecaptcha(action: string = RECAPTCHA_UPLOAD_ACTION): Promise<string> {
  const siteKey = getSiteKey()
  await loadRecaptchaScript(siteKey)

  const grecaptcha = window.grecaptcha
  if (!grecaptcha?.execute) {
    throw new RecaptchaError('reCAPTCHA no está disponible.')
  }

  return new Promise((resolve, reject) => {
    grecaptcha.ready(() => {
      grecaptcha
        .execute(siteKey, { action })
        .then((token) => {
          if (!token?.trim()) {
            reject(new RecaptchaError('reCAPTCHA no devolvió un token.'))
            return
          }
          resolve(token)
        })
        .catch(() => reject(new RecaptchaError('No se pudo generar el token de reCAPTCHA.')))
    })
  })
}