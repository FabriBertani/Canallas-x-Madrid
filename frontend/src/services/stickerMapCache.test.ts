import { afterEach, describe, expect, it, vi } from 'vitest'
import type { MapBounds, StickerMapItem } from '../types/sticker'
import {
  PIN_CACHE_STORAGE_KEY,
  PIN_CACHE_TTL_MS,
  boundsForFetch,
  clearStickerMapCache,
  fetchAndStoreStickers,
  loadStickersForViewport,
  padBounds,
  readVisibleStickers,
  regionCoversViewport,
} from './stickerMapCache'

const viewport: MapBounds = { west: -4, south: 40, east: -3, north: 41 }
const now = 1_700_000_000_000

function sticker(id: string, latitude: number, longitude: number): StickerMapItem {
  return {
    id,
    latitude,
    longitude,
    imagePath: `/api/stickers/${id}/image`,
    createdAtUtc: '2026-01-01T00:00:00.000Z',
  }
}

describe('sticker map cache', () => {
  afterEach(() => {
    clearStickerMapCache()
    vi.restoreAllMocks()
  })

  it('pads a normal viewport and treats a zoomed-in view as covered', () => {
    const padded = padBounds(viewport)

    expect(padded).toEqual({
      west: -4.5,
      south: 39.5,
      east: -2.5,
      north: 41.5,
    })
    expect(boundsForFetch(viewport)).toEqual(padded)
    expect(
      regionCoversViewport(padded, {
        west: -3.8,
        south: 40.2,
        east: -3.2,
        north: 40.8,
      }),
    ).toBe(true)
  })

  it('skips padding and coverage when the bounds cross the antimeridian', () => {
    const wrapped: MapBounds = { west: 170, south: 10, east: -170, north: 20 }

    expect(padBounds(wrapped)).toEqual(wrapped)
    expect(boundsForFetch(wrapped)).toEqual(wrapped)
    expect(regionCoversViewport(wrapped, wrapped)).toBe(false)
  })

  it('returns cached pins inside the viewport without fetching again', async () => {
    const visible = sticker('inside', 40.5, -3.5)
    const paddedOnly = sticker('padded', 39.6, -4.4)
    const fetchPage = vi.fn().mockResolvedValue({
      items: [visible, paddedOnly],
      nextCursor: null,
    })
    const signal = new AbortController().signal

    const first = await loadStickersForViewport(viewport, fetchPage, signal, now)

    expect(first).toEqual([visible])
    expect(fetchPage).toHaveBeenCalledTimes(1)
    expect(fetchPage).toHaveBeenCalledWith(padBounds(viewport), null, { signal })

    fetchPage.mockClear()
    const zoomed: MapBounds = { west: -3.8, south: 40.2, east: -3.2, north: 40.8 }
    const second = await loadStickersForViewport(zoomed, fetchPage, signal, now + 1_000)

    expect(second).toEqual([visible])
    expect(fetchPage).not.toHaveBeenCalled()
  })

  it('fetches again when the region is expired or does not cover the viewport', async () => {
    const fetchPage = vi.fn().mockResolvedValue({
      items: [sticker('a', 40.5, -3.5)],
      nextCursor: null,
    })
    const signal = new AbortController().signal
    await loadStickersForViewport(viewport, fetchPage, signal, now)
    fetchPage.mockClear()

    await loadStickersForViewport(viewport, fetchPage, signal, now + PIN_CACHE_TTL_MS)
    expect(fetchPage).toHaveBeenCalledTimes(1)

    fetchPage.mockClear()
    const far: MapBounds = { west: 10, south: 10, east: 11, north: 11 }
    await loadStickersForViewport(far, fetchPage, signal, now + 1_000)
    expect(fetchPage).toHaveBeenCalledWith(padBounds(far), null, { signal })
  })

  it('keeps the stored region when a later fetch fails or is aborted', async () => {
    const original = sticker('kept', 40.5, -3.5)
    const fetchPage = vi.fn().mockResolvedValue({ items: [original], nextCursor: null })
    await loadStickersForViewport(viewport, fetchPage, new AbortController().signal, now)
    const stored = localStorage.getItem(PIN_CACHE_STORAGE_KEY)
    const far: MapBounds = { west: 10, south: 10, east: 11, north: 11 }

    const failing = vi.fn().mockRejectedValue(new Error('network'))
    await expect(
      fetchAndStoreStickers(far, failing, new AbortController().signal, now + 1_000),
    ).rejects.toThrow('network')

    const controller = new AbortController()
    const aborted = vi.fn().mockImplementation(async () => {
      controller.abort()
      return { items: [sticker('new', 10.5, 10.5)], nextCursor: 'more' }
    })
    await expect(fetchAndStoreStickers(far, aborted, controller.signal, now + 1_000)).rejects.toMatchObject({
      name: 'AbortError',
    })

    expect(localStorage.getItem(PIN_CACHE_STORAGE_KEY)).toBe(stored)
    expect(readVisibleStickers(viewport, now + 1_000)?.map((item) => item.id)).toEqual(['kept'])
  })

  it('serves pins from memory when localStorage throws', async () => {
    const setItem = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('quota')
    })
    const fetchPage = vi.fn().mockResolvedValue({
      items: [sticker('memory', 40.5, -3.5)],
      nextCursor: null,
    })

    await fetchAndStoreStickers(viewport, fetchPage, new AbortController().signal, now)

    expect(localStorage.getItem(PIN_CACHE_STORAGE_KEY)).toBeNull()
    expect(readVisibleStickers(viewport, now)?.map((item) => item.id)).toEqual(['memory'])
    setItem.mockRestore()
  })
})
