import { mount, flushPromises } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import { ApiProblemError, buildStickerUploadFormData, uploadSticker } from '../services/api'
import UploadView from './UploadView.vue'

vi.mock('../services/recaptcha', () => ({
  executeRecaptcha: vi.fn(),
}))

vi.mock('../services/api', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../services/api')>()
  return {
    ...actual,
    uploadSticker: vi.fn(),
  }
})

vi.mock('../components/PhotoUploader.vue', async () => {
  const { defineComponent } = await import('vue')
  return {
    default: defineComponent({
      name: 'PhotoUploader',
      emits: ['update:file', 'update:error'],
      mounted() {
        this.$emit(
          'update:file',
          new File([new Uint8Array([1])], 'a.jpg', { type: 'image/jpeg' }),
        )
      },
      template: '<div data-testid="photo-uploader" />',
    }),
  }
})

vi.mock('../components/ManualLocationPicker.vue', async () => {
  const { defineComponent } = await import('vue')
  return {
    default: defineComponent({
      name: 'ManualLocationPicker',
      props: ['modelValue'],
      emits: ['update:modelValue'],
      mounted() {
        this.$emit('update:modelValue', { latitude: 40.4168, longitude: -3.7038 })
      },
      template: '<div data-testid="manual-picker" />',
    }),
  }
})

import { executeRecaptcha } from '../services/recaptcha'

describe('UploadView', () => {
  it('builds multipart fields in contract order', () => {
    const file = new File([new Uint8Array([1])], 'a.jpg', { type: 'image/jpeg' })
    const form = buildStickerUploadFormData({
      recaptchaToken: 'token-1',
      latitude: 40.4,
      longitude: -3.7,
      image: file,
    })
    expect([...form.keys()]).toEqual([
      'recaptchaToken',
      'latitude',
      'longitude',
      'image',
    ])
  })

  it('requests a fresh CAPTCHA token on each retry and shows pending confirmation', async () => {
    const execute = vi.mocked(executeRecaptcha)
    const upload = vi.mocked(uploadSticker)

    execute.mockResolvedValueOnce('token-a')
    upload.mockRejectedValueOnce(new ApiProblemError({ detail: 'falló el envío' }, 500))

    const wrapper = mount(UploadView)
    await flushPromises()

    const submit = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Enviar para moderación'))
    await submit?.trigger('click')
    await flushPromises()

    expect(execute).toHaveBeenCalledWith('sticker_upload')
    expect(upload).toHaveBeenCalledTimes(1)
    expect(wrapper.text()).toMatch(/falló el envío/)

    execute.mockResolvedValueOnce('token-b')
    upload.mockResolvedValueOnce({ id: 'sticker-1', status: 'pending' })

    const retry = wrapper.findAll('button').find((btn) => btn.text().includes('Reintentar'))
    await retry?.trigger('click')
    await flushPromises()

    expect(execute).toHaveBeenCalledTimes(2)
    const firstFd = upload.mock.calls[0]?.[0] as FormData
    const secondFd = upload.mock.calls[1]?.[0] as FormData
    expect(firstFd.get('recaptchaToken')).toBe('token-a')
    expect(secondFd.get('recaptchaToken')).toBe('token-b')
    expect(wrapper.text()).toMatch(/pendiente/)
    expect(wrapper.text()).toMatch(/sticker-1/)
  })
})
