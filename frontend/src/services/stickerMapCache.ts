import type { MapBounds, StickerMapItem, StickerMapResponse } from '../types/sticker'

export const PIN_CACHE_STORAGE_KEY = 'canallas.approvedStickers.v1'
export const PIN_CACHE_TTL_MS = 10 * 60 * 1000

const PAD_FRACTION = 0.5

export type StickerPageFetcher = (
  bounds: MapBounds,
  cursor?: string | null,
  options?: { signal?: AbortSignal },
) => Promise<StickerMapResponse>

interface StoredRegion extends MapBounds {
  fetchedAt: number
  items: StickerMapItem[]
}

let memoryRegion: StoredRegion | null = null
let persistEnabled = true

export function padBounds(bounds: MapBounds): MapBounds {
  if (bounds.east < bounds.west) {
    return { ...bounds }
  }

  const padX = (bounds.east - bounds.west) * PAD_FRACTION
  const padY = (bounds.north - bounds.south) * PAD_FRACTION

  return {
    west: Math.max(-180, bounds.west - padX),
    south: Math.max(-90, bounds.south - padY),
    east: Math.min(180, bounds.east + padX),
    north: Math.min(90, bounds.north + padY),
  }
}

export function boundsForFetch(bounds: MapBounds): MapBounds {
  if (bounds.east < bounds.west) {
    return { ...bounds }
  }
  return padBounds(bounds)
}

export function regionCoversViewport(region: MapBounds, viewport: MapBounds): boolean {
  if (region.east < region.west || viewport.east < viewport.west) {
    return false
  }

  return (
    viewport.west >= region.west &&
    viewport.east <= region.east &&
    viewport.south >= region.south &&
    viewport.north <= region.north
  )
}

export function filterItemsInBounds(items: readonly StickerMapItem[], bounds: MapBounds): StickerMapItem[] {
  if (bounds.east < bounds.west) {
    return [...items]
  }

  return items.filter(
    (item) =>
      item.longitude >= bounds.west &&
      item.longitude <= bounds.east &&
      item.latitude >= bounds.south &&
      item.latitude <= bounds.north,
  )
}

export function readVisibleStickers(viewport: MapBounds, now = Date.now()): StickerMapItem[] | null {
  const stored = loadStored()
  if (!stored) {
    return null
  }
  if (now - stored.fetchedAt >= PIN_CACHE_TTL_MS) {
    return null
  }
  if (!regionCoversViewport(stored, viewport)) {
    return null
  }
  return filterItemsInBounds(stored.items, viewport)
}

export async function fetchAndStoreStickers(
  viewport: MapBounds,
  fetchPage: StickerPageFetcher,
  signal: AbortSignal,
  now = Date.now(),
): Promise<StickerMapItem[]> {
  const queryBounds = boundsForFetch(viewport)
  const collected = new Map<string, StickerMapItem>()
  let cursor: string | null = null

  do {
    if (signal.aborted) {
      throw new DOMException('The operation was aborted.', 'AbortError')
    }
    const page = await fetchPage(queryBounds, cursor, { signal })
    if (signal.aborted) {
      throw new DOMException('The operation was aborted.', 'AbortError')
    }
    for (const item of page.items) {
      collected.set(item.id, item)
    }
    cursor = page.nextCursor
  } while (cursor)

  const items = [...collected.values()]
  saveRegion({
    ...queryBounds,
    fetchedAt: now,
    items,
  })
  return filterItemsInBounds(items, viewport)
}

export async function loadStickersForViewport(
  viewport: MapBounds,
  fetchPage: StickerPageFetcher,
  signal: AbortSignal,
  now = Date.now(),
): Promise<StickerMapItem[]> {
  const cached = readVisibleStickers(viewport, now)
  if (cached) {
    return cached
  }
  return fetchAndStoreStickers(viewport, fetchPage, signal, now)
}

export function clearStickerMapCache(): void {
  memoryRegion = null
  persistEnabled = true
  try {
    localStorage.removeItem(PIN_CACHE_STORAGE_KEY)
  } catch {
    persistEnabled = false
  }
}

function loadStored(): StoredRegion | null {
  if (!persistEnabled) {
    return memoryRegion
  }

  try {
    const raw = localStorage.getItem(PIN_CACHE_STORAGE_KEY)
    if (!raw) {
      memoryRegion = null
      return null
    }
    const parsed: unknown = JSON.parse(raw)
    if (!isStoredRegion(parsed)) {
      memoryRegion = null
      return null
    }
    memoryRegion = parsed
    return parsed
  } catch {
    persistEnabled = false
    return memoryRegion
  }
}

function saveRegion(region: StoredRegion): void {
  memoryRegion = region
  if (!persistEnabled) {
    return
  }
  try {
    localStorage.setItem(PIN_CACHE_STORAGE_KEY, JSON.stringify(region))
  } catch {
    persistEnabled = false
  }
}

function isStoredRegion(value: unknown): value is StoredRegion {
  if (!value || typeof value !== 'object') {
    return false
  }
  const region = value as StoredRegion
  return (
    Number.isFinite(region.west) &&
    Number.isFinite(region.south) &&
    Number.isFinite(region.east) &&
    Number.isFinite(region.north) &&
    Number.isFinite(region.fetchedAt) &&
    Array.isArray(region.items) &&
    region.items.every(isSticker)
  )
}

function isSticker(value: unknown): value is StickerMapItem {
  if (!value || typeof value !== 'object') {
    return false
  }
  const item = value as StickerMapItem
  return (
    typeof item.id === 'string' &&
    Number.isFinite(item.latitude) &&
    Number.isFinite(item.longitude) &&
    typeof item.imagePath === 'string' &&
    typeof item.createdAtUtc === 'string'
  )
}
