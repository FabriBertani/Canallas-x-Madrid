import { afterEach, describe, expect, it, vi } from 'vitest'
import { environment } from '../config/environment'
import { resolveApiUrl } from './api'
import {
  STICKER_IMAGE_CACHE_LIMIT,
  STICKER_IMAGE_CACHE_NAME,
  clearStickerImageMemory,
  getStickerImageObjectUrl,
  resetStickerImageCache,
} from './stickerImageCache'

function installCacheStorage() {
  const store = new Map<string, Response>()
  const cache = {
    async match(request: RequestInfo | URL): Promise<Response | undefined> {
      const url = request instanceof Request ? request.url : String(request)
      const found = store.get(url)
      return found ? found.clone() : undefined
    },
    async put(request: RequestInfo | URL, response: Response): Promise<void> {
      const url = request instanceof Request ? request.url : String(request)
      store.set(url, response.clone())
    },
    async delete(request: RequestInfo | URL): Promise<boolean> {
      const url = request instanceof Request ? request.url : String(request)
      return store.delete(url)
    },
  }
  const open = vi.fn().mockResolvedValue(cache)
  vi.stubGlobal('caches', {
    open,
    delete: vi.fn(async (name: string) => {
      if (name === STICKER_IMAGE_CACHE_NAME) {
        store.clear()
      }
      return true
    }),
  })
  return { store, open }
}

describe('sticker image cache', () => {
  afterEach(async () => {
    await resetStickerImageCache()
    vi.unstubAllGlobals()
    vi.restoreAllMocks()
  })

  it('reads memory, then Cache Storage, then the network', async () => {
    const { store, open } = installCacheStorage()
    const fetchMock = vi.fn().mockResolvedValue(
      new Response('photo', {
        status: 200,
        headers: { 'Content-Type': 'image/jpeg' },
      }),
    )
    vi.stubGlobal('fetch', fetchMock)
    const imagePath = '/api/stickers/a/image'
    const requestUrl = resolveApiUrl(imagePath)

    const first = await getStickerImageObjectUrl(imagePath)
    const second = await getStickerImageObjectUrl(imagePath)

    expect(first).toBe(second)
    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(fetchMock).toHaveBeenCalledWith(requestUrl, { signal: undefined })
    expect(open).toHaveBeenCalledWith(STICKER_IMAGE_CACHE_NAME)
    expect(store.has(requestUrl)).toBe(true)

    clearStickerImageMemory()
    const fromCache = await getStickerImageObjectUrl(imagePath)

    expect(fromCache).not.toBe(first)
    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(fromCache.startsWith('blob:')).toBe(true)
  })

  it('keeps a repeat open in memory when Cache Storage is unavailable', async () => {
    vi.stubGlobal('caches', undefined)
    const fetchMock = vi.fn().mockResolvedValue(new Response('photo', { status: 200 }))
    vi.stubGlobal('fetch', fetchMock)

    const first = await getStickerImageObjectUrl('/api/stickers/b/image')
    const second = await getStickerImageObjectUrl('/api/stickers/b/image')

    expect(second).toBe(first)
    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(first.startsWith('blob:')).toBe(true)
  })

  it('drops the oldest cached photo after the entry cap', async () => {
    const { store } = installCacheStorage()
    const fetchMock = vi.fn(async () => new Response('photo', { status: 200 }))
    vi.stubGlobal('fetch', fetchMock)

    for (let index = 0; index <= STICKER_IMAGE_CACHE_LIMIT; index += 1) {
      await getStickerImageObjectUrl(`/api/stickers/${index}/image`)
    }

    expect(store.size).toBe(STICKER_IMAGE_CACHE_LIMIT)
    expect(store.has(`${environment.apiBaseUrl}/api/stickers/0/image`)).toBe(false)
    expect(store.has(`${environment.apiBaseUrl}/api/stickers/${STICKER_IMAGE_CACHE_LIMIT}/image`)).toBe(
      true,
    )
  })
})
