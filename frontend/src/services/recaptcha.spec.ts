import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

vi.mock('../config/environment', () => ({
  environment: { recaptchaSiteKey: 'test-site-key' },
}))

function clearRecaptchaDom(): void {
  document.head
    .querySelectorAll('script[data-canallas-recaptcha]')
    .forEach((node) => node.remove())
  delete (window as { grecaptcha?: unknown }).grecaptcha
}

describe('recaptcha service', () => {
  beforeEach(() => {
    vi.resetModules()
    clearRecaptchaDom()
    vi.useRealTimers()
  })

  afterEach(() => {
    vi.restoreAllMocks()
    clearRecaptchaDom()
    vi.useRealTimers()
  })

  it('rejects when script loads but grecaptcha never appears', async () => {
    vi.useFakeTimers()
    const appendSpy = vi.spyOn(document.head, 'appendChild').mockImplementation((node) => {
      const script = node as HTMLScriptElement
      if (script.tagName === 'SCRIPT') {
        queueMicrotask(() => {
          script.onload?.(new Event('load') as Event & { target: HTMLScriptElement })
        })
      }
      return node
    })

    const { executeRecaptcha, GRECAPTCHA_WAIT_MS } = await import('./recaptcha')
    const assertion = expect(executeRecaptcha()).rejects.toMatchObject({
      name: 'RecaptchaError',
      message: 'reCAPTCHA no está disponible.',
    })

    await vi.advanceTimersByTimeAsync(GRECAPTCHA_WAIT_MS + 200)
    await assertion
    appendSpy.mockRestore()
  })

  it('resolves token after script load and grecaptcha becomes ready', async () => {
    const execute = vi.fn().mockResolvedValue('token-abc')
    const appendSpy = vi.spyOn(document.head, 'appendChild').mockImplementation((node) => {
      const script = node as HTMLScriptElement
      if (script.tagName === 'SCRIPT') {
        queueMicrotask(() => {
          window.grecaptcha = {
            ready: (callback: () => void) => callback(),
            execute,
          }
          script.onload?.(new Event('load') as Event & { target: HTMLScriptElement })
        })
      }
      return node
    })

    const { executeRecaptcha } = await import('./recaptcha')
    await expect(executeRecaptcha('sticker_upload')).resolves.toBe('token-abc')
    expect(execute).toHaveBeenCalledWith('test-site-key', { action: 'sticker_upload' })
    appendSpy.mockRestore()
  })

  it('retries after script load error', async () => {
    let injected = 0
    const appendSpy = vi.spyOn(document.head, 'appendChild').mockImplementation((node) => {
      const script = node as HTMLScriptElement
      if (script.tagName === 'SCRIPT') {
        injected += 1
        queueMicrotask(() => {
          if (injected === 1) {
            script.onerror?.(new Event('error') as Event & { target: HTMLScriptElement })
            return
          }
          window.grecaptcha = {
            ready: (callback: () => void) => callback(),
            execute: vi.fn().mockResolvedValue('token-retry'),
          }
          script.onload?.(new Event('load') as Event & { target: HTMLScriptElement })
        })
      }
      return node
    })

    const { executeRecaptcha } = await import('./recaptcha')
    await expect(executeRecaptcha()).rejects.toMatchObject({
      message: 'No se pudo cargar reCAPTCHA.',
    })
    await expect(executeRecaptcha()).resolves.toBe('token-retry')
    expect(injected).toBe(2)
    appendSpy.mockRestore()
  })

  it('uses an already-complete script without injecting another', async () => {
    const execute = vi.fn().mockResolvedValue('token-existing')
    window.grecaptcha = {
      ready: (callback: () => void) => callback(),
      execute,
    }

    const script = document.createElement('script')
    script.dataset.canallasRecaptcha = 'true'
    script.src = 'https://www.google.com/recaptcha/api.js?render=test-site-key'
    Object.defineProperty(script, 'complete', { value: true, configurable: true })
    document.head.appendChild(script)

    const appendSpy = vi.spyOn(document.head, 'appendChild')

    const { executeRecaptcha } = await import('./recaptcha')
    await expect(executeRecaptcha()).resolves.toBe('token-existing')
    expect(appendSpy).not.toHaveBeenCalled()
    appendSpy.mockRestore()
  })

  it('waitForGrecaptcha resolves when execute appears during poll', async () => {
    vi.useFakeTimers()
    const { waitForGrecaptcha } = await import('./recaptcha')

    const assertion = expect(waitForGrecaptcha(500)).resolves.toBeUndefined()
    await vi.advanceTimersByTimeAsync(50)
    window.grecaptcha = {
      ready: (cb: () => void) => cb(),
      execute: vi.fn(),
    }
    await vi.advanceTimersByTimeAsync(50)
    await assertion
  })
})