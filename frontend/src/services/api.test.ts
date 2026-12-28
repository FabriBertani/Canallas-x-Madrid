import { afterEach, describe, expect, it, vi } from 'vitest'
import { environment } from '../config/environment'
import {
  ApiProblemError,
  apiRequest,
  buildStickerUploadFormData,
  deleteSticker,
  getApprovedStickers,
  resolveApiUrl,
} from './api'

describe('api client', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('resolves relative API paths on the API origin', () => {
    expect(resolveApiUrl('/api/stickers?west=-4')).toBe(
      `${environment.apiBaseUrl}/api/stickers?west=-4`,
    )
    expect(resolveApiUrl('/api/admin/stickers/abc/image')).toBe(
      `${environment.apiBaseUrl}/api/admin/stickers/abc/image`,
    )
  })

  it('rejects off-origin and non-API paths', () => {
    expect(() => resolveApiUrl('https://evil.example/x')).toThrow(/no permitida/)
    expect(() => resolveApiUrl('//evil.example/x')).toThrow(/no permitida/)
    expect(() => resolveApiUrl('/\\evil.example')).toThrow(/no permitida/)
    expect(() => resolveApiUrl('/api/../secret')).toThrow(/no permitida/)
  })

  it('parses successful JSON responses', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        new Response(JSON.stringify({ items: [], nextCursor: null }), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        }),
      ),
    )

    const data = await getApprovedStickers({
      west: -4,
      south: 40,
      east: -3,
      north: 41,
    })

    expect(data.items).toEqual([])
    expect(data.nextCursor).toBeNull()
  })

  it('treats HTTP 204 as an empty success', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(new Response(null, { status: 204 })),
    )

    const result = await deleteSticker('abc', { accessToken: 'token' })
    expect(result).toEqual({ kind: 'no-content' })
  })

  it('orders sticker upload multipart fields per API contract', () => {
    const file = new File([new Uint8Array([9])], 'photo.png', { type: 'image/png' })
    const formData = buildStickerUploadFormData({
      recaptchaToken: 'captcha',
      latitude: 40.1,
      longitude: -3.6,
      image: file,
    })
    expect([...formData.keys()]).toEqual([
      'recaptchaToken',
      'latitude',
      'longitude',
      'image',
    ])
  })

  it('maps ProblemDetails failures to ApiProblemError', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({
            type: 'https://httpstatuses.com/400',
            title: 'Validation failed',
            status: 400,
            detail: 'Invalid bounds.',
          }),
          {
            status: 400,
            headers: { 'Content-Type': 'application/problem+json' },
          },
        ),
      ),
    )

    await expect(apiRequest('/api/stickers', { method: 'GET' })).rejects.toSatisfy(
      (error: unknown) =>
        error instanceof ApiProblemError &&
        error.status === 400 &&
        error.problem.detail === 'Invalid bounds.',
    )
  })
})
