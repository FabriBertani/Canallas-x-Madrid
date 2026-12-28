import { mount } from '@vue/test-utils'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { MAX_IMAGE_BYTES } from '../types/upload'
import PhotoUploader from './PhotoUploader.vue'

const ANDROID_PHONE_UA =
  'Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36'
const ANDROID_TABLET_UA =
  'Mozilla/5.0 (Linux; Android 14; Pixel Tablet) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36'
const IPHONE_UA =
  'Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1'
const IPAD_UA =
  'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Safari/605.1.15'

function stubUserAgent(userAgent: string): void {
  vi.stubGlobal('navigator', { userAgent })
}

function chooser(): HTMLElement | null {
  return document.body.querySelector('[data-testid="photo-source-chooser"]')
}

describe('PhotoUploader', () => {
  afterEach(() => {
    document.body.innerHTML = ''
    document.body.style.overflow = ''
    vi.restoreAllMocks()
    vi.unstubAllGlobals()
  })

  it('opens the file picker directly outside Android', async () => {
    const wrapper = mount(PhotoUploader)
    const input = wrapper.get('[data-testid="gallery-input"]')
    const click = vi.spyOn(input.element as HTMLInputElement, 'click').mockImplementation(() => {})

    await wrapper.get('[data-testid="pick-photo"]').trigger('click')

    expect(click).toHaveBeenCalledOnce()
    expect(input.attributes('accept')).toBe('image/jpeg,image/png,image/webp')
    expect(input.attributes('capture')).toBeUndefined()
    expect(input.attributes('multiple')).toBeUndefined()
    expect(wrapper.find('[data-testid="camera-input"]').exists()).toBe(false)
    expect(chooser()).toBeNull()
  })

  it('keeps the WebKit picker on iPhone and iPad', async () => {
    for (const userAgent of [IPHONE_UA, IPAD_UA]) {
      stubUserAgent(userAgent)
      const wrapper = mount(PhotoUploader)
      const input = wrapper.get('[data-testid="gallery-input"]')
      const click = vi.spyOn(input.element as HTMLInputElement, 'click').mockImplementation(() => {})

      await wrapper.get('[data-testid="pick-photo"]').trigger('click')

      expect(click).toHaveBeenCalledOnce()
      expect(input.attributes('capture')).toBeUndefined()
      expect(input.attributes('multiple')).toBeUndefined()
      expect(wrapper.find('[data-testid="camera-input"]').exists()).toBe(false)
      expect(chooser()).toBeNull()
      wrapper.unmount()
      vi.unstubAllGlobals()
    }
  })

  it('asks Android phones and tablets to choose camera or gallery', async () => {
    for (const userAgent of [ANDROID_PHONE_UA, ANDROID_TABLET_UA]) {
      stubUserAgent(userAgent)
      const wrapper = mount(PhotoUploader)
      const gallery = wrapper.get('[data-testid="gallery-input"]')
      const camera = wrapper.get('[data-testid="camera-input"]')

      expect(gallery.attributes('accept')).toBe('image/*')
      expect(gallery.attributes('capture')).toBeUndefined()
      expect(gallery.attributes('multiple')).toBeUndefined()
      expect(camera.attributes('accept')).toBe('image/*')
      expect(camera.attributes('capture')).toBe('environment')
      expect(camera.attributes('multiple')).toBeUndefined()

      await wrapper.get('[data-testid="pick-photo"]').trigger('click')
      expect(chooser()?.textContent).toMatch(/Cámara/)
      expect(chooser()?.textContent).toMatch(/Galería/)
      expect(document.body.style.overflow).toBe('hidden')

      wrapper.unmount()
      expect(chooser()).toBeNull()
      vi.unstubAllGlobals()
    }
  })

  it('opens the camera or the gallery from the Android chooser', async () => {
    stubUserAgent(ANDROID_PHONE_UA)
    const wrapper = mount(PhotoUploader)
    const galleryClick = vi
      .spyOn(wrapper.get('[data-testid="gallery-input"]').element as HTMLInputElement, 'click')
      .mockImplementation(() => {})
    const cameraClick = vi
      .spyOn(wrapper.get('[data-testid="camera-input"]').element as HTMLInputElement, 'click')
      .mockImplementation(() => {})

    await wrapper.get('[data-testid="pick-photo"]').trigger('click')
    chooser()?.querySelector<HTMLButtonElement>('[data-testid="choose-camera"]')?.click()
    await wrapper.vm.$nextTick()

    expect(cameraClick).toHaveBeenCalledOnce()
    expect(galleryClick).not.toHaveBeenCalled()
    expect(chooser()).toBeNull()

    await wrapper.get('[data-testid="pick-photo"]').trigger('click')
    chooser()?.querySelector<HTMLButtonElement>('[data-testid="choose-gallery"]')?.click()
    await wrapper.vm.$nextTick()

    expect(galleryClick).toHaveBeenCalledOnce()
    expect(cameraClick).toHaveBeenCalledOnce()
    expect(chooser()).toBeNull()
    expect(document.body.style.overflow).toBe('')
  })

  it('closes the Android chooser from cancel, backdrop, and escape', async () => {
    stubUserAgent(ANDROID_PHONE_UA)
    const wrapper = mount(PhotoUploader)

    await wrapper.get('[data-testid="pick-photo"]').trigger('click')
    chooser()?.querySelector<HTMLButtonElement>('[data-testid="cancel-photo-source"]')?.click()
    await wrapper.vm.$nextTick()
    expect(chooser()).toBeNull()

    await wrapper.get('[data-testid="pick-photo"]').trigger('click')
    chooser()?.click()
    await wrapper.vm.$nextTick()
    expect(chooser()).toBeNull()

    await wrapper.get('[data-testid="pick-photo"]').trigger('click')
    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }))
    await wrapper.vm.$nextTick()
    expect(chooser()).toBeNull()
    expect(document.body.style.overflow).toBe('')
  })

  it('rejects a selection of more than one photo', async () => {
    const wrapper = mount(PhotoUploader)
    const first = new File([new Uint8Array([1])], 'a.jpg', { type: 'image/jpeg' })
    const second = new File([new Uint8Array([2])], 'b.jpg', { type: 'image/jpeg' })
    const input = wrapper.get('[data-testid="gallery-input"]')

    Object.defineProperty(input.element, 'files', {
      value: [first, second],
      configurable: true,
    })
    await input.trigger('change')

    expect(wrapper.emitted('update:file')?.at(-1)).toEqual([null])
    expect(wrapper.emitted('update:error')?.at(-1)?.[0]).toMatch(/una sola foto/)
    expect(wrapper.text()).toMatch(/una sola foto/)
    expect((input.element as HTMLInputElement).value).toBe('')
  })

  it('rejects oversize files and emits validation error', async () => {
    const wrapper = mount(PhotoUploader)
    const oversized = new File([new Uint8Array(8)], 'big.jpg', { type: 'image/jpeg' })
    Object.defineProperty(oversized, 'size', { value: MAX_IMAGE_BYTES })

    const input = wrapper.get('[data-testid="gallery-input"]')
    Object.defineProperty(input.element, 'files', {
      value: [oversized],
      configurable: true,
    })
    await input.trigger('change')

    expect(wrapper.emitted('update:file')?.at(-1)).toEqual([null])
    expect(wrapper.emitted('update:error')?.at(-1)?.[0]).toMatch(/5 MB/)
    expect(wrapper.text()).toMatch(/5 MB/)
  })

  it('emits preview for valid files and revokes URL on unmount', async () => {
    const revoke = vi.spyOn(URL, 'revokeObjectURL')
    const create = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:preview')

    const wrapper = mount(PhotoUploader)
    const file = new File([new Uint8Array([1, 2, 3])], 'ok.webp', { type: 'image/webp' })

    const input = wrapper.get('[data-testid="gallery-input"]')
    Object.defineProperty(input.element, 'files', {
      value: [file],
      configurable: true,
    })
    await input.trigger('change')

    expect(wrapper.emitted('update:file')?.at(-1)).toEqual([file])
    expect(wrapper.emitted('update:previewUrl')?.at(-1)).toEqual(['blob:preview'])
    expect(create).toHaveBeenCalled()

    wrapper.unmount()
    expect(revoke).toHaveBeenCalledWith('blob:preview')
  })
})
