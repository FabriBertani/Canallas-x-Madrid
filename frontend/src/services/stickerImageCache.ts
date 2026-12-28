import { resolveApiUrl } from './api'

export const STICKER_IMAGE_CACHE_NAME = 'canallas-sticker-images-v1'
export const STICKER_IMAGE_INDEX_KEY = 'canallas.stickerImageKeys.v1'
export const STICKER_IMAGE_CACHE_LIMIT = 200

const memoryUrls = new Map<string, string>()
let keyOrder: string[] = []
let indexLoaded = false
let indexPersistEnabled = true

export async function getStickerImageObjectUrl(imagePath: string, signal?: AbortSignal): Promise<string> {
  const requestUrl = resolveApiUrl(imagePath)
  const remembered = memoryUrls.get(requestUrl)
  if (remembered) {
    return remembered
  }

  const cache = await openImageCache()
  if (cache) {
    try {
      const match = await cache.match(requestUrl)
      if (match) {
        const blob = await match.blob()
        if (signal?.aborted) {
          throw new DOMException('The operation was aborted.', 'AbortError')
        }
        return rememberObjectUrl(requestUrl, blob)
      }
    } catch (err) {
      if (isAbortError(err)) {
        throw err
      }
    }
  }

  const response = await fetch(requestUrl, { signal })
  if (!response.ok) {
    throw new Error(`No se pudo cargar la imagen (${response.status}).`)
  }
  const cachedResponse = cache ? response.clone() : null
  const blob = await response.blob()
  if (signal?.aborted) {
    throw new DOMException('The operation was aborted.', 'AbortError')
  }

  if (cache && cachedResponse) {
    try {
      await storeImage(cache, requestUrl, cachedResponse)
    } catch (err) {
      if (isAbortError(err)) {
        throw err
      }
    }
  }

  return rememberObjectUrl(requestUrl, blob)
}

export function clearStickerImageMemory(): void {
  memoryUrls.clear()
}

export async function resetStickerImageCache(): Promise<void> {
  for (const objectUrl of memoryUrls.values()) {
    URL.revokeObjectURL(objectUrl)
  }
  memoryUrls.clear()
  keyOrder = []
  indexLoaded = false
  indexPersistEnabled = true
  try {
    localStorage.removeItem(STICKER_IMAGE_INDEX_KEY)
  } catch {
    indexPersistEnabled = false
  }
  if (typeof caches === 'undefined') {
    return
  }
  try {
    await caches.delete(STICKER_IMAGE_CACHE_NAME)
  } catch {
    // Cache Storage is optional.
  }
}

function rememberObjectUrl(requestUrl: string, blob: Blob): string {
  const objectUrl = URL.createObjectURL(blob)
  memoryUrls.set(requestUrl, objectUrl)
  return objectUrl
}

async function openImageCache(): Promise<Cache | null> {
  if (typeof caches === 'undefined') {
    return null
  }
  try {
    return await caches.open(STICKER_IMAGE_CACHE_NAME)
  } catch {
    return null
  }
}

async function storeImage(cache: Cache, requestUrl: string, response: Response): Promise<void> {
  await cache.put(requestUrl, response)

  const keys = readIndex().filter((key) => key !== requestUrl)
  keys.push(requestUrl)
  while (keys.length > STICKER_IMAGE_CACHE_LIMIT) {
    const oldest = keys.shift()
    if (!oldest) {
      break
    }
    await cache.delete(oldest)
    revokeMemoryUrl(oldest)
  }
  writeIndex(keys)
}

function revokeMemoryUrl(requestUrl: string): void {
  const objectUrl = memoryUrls.get(requestUrl)
  if (!objectUrl) {
    return
  }
  URL.revokeObjectURL(objectUrl)
  memoryUrls.delete(requestUrl)
}

function readIndex(): string[] {
  if (indexLoaded) {
    return keyOrder
  }
  indexLoaded = true
  if (!indexPersistEnabled) {
    return keyOrder
  }
  try {
    const raw = localStorage.getItem(STICKER_IMAGE_INDEX_KEY)
    if (!raw) {
      keyOrder = []
      return keyOrder
    }
    const parsed: unknown = JSON.parse(raw)
    keyOrder = Array.isArray(parsed) ? parsed.filter((key) => typeof key === 'string') : []
    return keyOrder
  } catch {
    indexPersistEnabled = false
    return keyOrder
  }
}

function writeIndex(keys: string[]): void {
  keyOrder = keys
  indexLoaded = true
  if (!indexPersistEnabled) {
    return
  }
  try {
    localStorage.setItem(STICKER_IMAGE_INDEX_KEY, JSON.stringify(keys))
  } catch {
    indexPersistEnabled = false
  }
}

function isAbortError(err: unknown): boolean {
  return err instanceof DOMException && err.name === 'AbortError'
}
