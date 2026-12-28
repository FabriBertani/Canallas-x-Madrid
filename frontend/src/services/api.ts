import { environment } from '../config/environment'
import type {
  AdminModerationActionResponse,
  AdminStickerListResponse,
  MapBounds,
  StickerMapResponse,
  StickerModerationStatus,
} from '../types/sticker'
import type { StickerUploadFields, UploadStickerResponse } from '../types/upload'

export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  [key: string]: unknown
}

export class ApiProblemError extends Error {
  readonly problem: ProblemDetails

  readonly status: number

  constructor(problem: ProblemDetails, status: number) {
    super(problem.detail ?? problem.title ?? `HTTP ${status}`)
    this.name = 'ApiProblemError'
    this.problem = problem
    this.status = status
  }
}

export type ApiRequestOptions = {
  signal?: AbortSignal
  accessToken?: string
}

export function resolveApiUrl(path: string): string {
  const pathOnly = path.split(/[?#]/, 1)[0] ?? ''
  const hasScheme = /^[a-zA-Z][a-zA-Z+\-.]*:/.test(path)
  if (
    hasScheme ||
    path.startsWith('//') ||
    path.includes('\\') ||
    pathOnly.includes('//') ||
    !path.startsWith('/api/')
  ) {
    throw new Error('Ruta de API no permitida.')
  }

  const url = new URL(path, environment.apiBaseUrl)
  const apiOrigin = new URL(environment.apiBaseUrl).origin
  if (url.origin !== apiOrigin || !url.pathname.startsWith('/api/')) {
    throw new Error('Ruta de API no permitida.')
  }

  return url.href
}

function buildHeaders(accessToken?: string, extra?: HeadersInit): Headers {
  const headers = new Headers(extra)
  if (accessToken) {
    headers.set('Authorization', `Bearer ${accessToken}`)
  }
  return headers
}

async function parseJsonBody<T>(response: Response): Promise<T> {
  const text = await response.text()
  if (!text) {
    throw new ApiProblemError(
      { title: 'Empty response body', status: response.status },
      response.status,
    )
  }
  return JSON.parse(text) as T
}

async function readProblem(response: Response): Promise<ProblemDetails> {
  const contentType = response.headers.get('content-type') ?? ''
  if (contentType.includes('json')) {
    try {
      return (await response.json()) as ProblemDetails
    } catch {
      // fall through
    }
  }
  return {
    title: 'Request failed',
    status: response.status,
    detail: response.statusText || undefined,
  }
}

export async function apiRequest<T>(
  path: string,
  init: RequestInit,
  options?: ApiRequestOptions,
): Promise<T | undefined> {
  const response = await fetch(resolveApiUrl(path), {
    ...init,
    signal: options?.signal,
    headers: buildHeaders(options?.accessToken, init.headers),
  })

  if (response.status === 204) {
    if (!response.ok) {
      throw new ApiProblemError(await readProblem(response), response.status)
    }
    return undefined
  }

  if (!response.ok) {
    throw new ApiProblemError(await readProblem(response), response.status)
  }

  const contentType = response.headers.get('content-type') ?? ''
  if (contentType.includes('json')) {
    return parseJsonBody<T>(response)
  }

  return undefined
}

export async function getApprovedStickers(
  bounds: MapBounds,
  cursor?: string | null,
  options?: ApiRequestOptions,
): Promise<StickerMapResponse> {
  const params = new URLSearchParams({
    west: String(bounds.west),
    south: String(bounds.south),
    east: String(bounds.east),
    north: String(bounds.north),
  })
  if (cursor) {
    params.set('cursor', cursor)
  }
  const result = await apiRequest<StickerMapResponse>(
    `/api/stickers?${params.toString()}`,
    { method: 'GET' },
    options,
  )
  return result ?? { items: [], nextCursor: null }
}

export async function getAdminStickers(
  status: StickerModerationStatus,
  cursor?: string | null,
  options?: ApiRequestOptions,
): Promise<AdminStickerListResponse> {
  const params = new URLSearchParams({ status })
  if (cursor) {
    params.set('cursor', cursor)
  }
  const result = await apiRequest<AdminStickerListResponse>(
    `/api/admin/stickers?${params.toString()}`,
    { method: 'GET' },
    options,
  )
  return result ?? { items: [], nextCursor: null }
}

export function buildStickerUploadFormData(fields: StickerUploadFields): FormData {
  const formData = new FormData()
  formData.append('recaptchaToken', fields.recaptchaToken)
  formData.append('latitude', String(fields.latitude))
  formData.append('longitude', String(fields.longitude))
  formData.append('image', fields.image, fields.image.name || 'upload.jpg')
  return formData
}

export async function uploadSticker(formData: FormData, options?: ApiRequestOptions,): Promise<UploadStickerResponse> {
  const result = await apiRequest<UploadStickerResponse>(
    '/api/stickers',
    { method: 'POST', body: formData },
    options,
  )
  if (!result) {
    throw new ApiProblemError({ title: 'Upload returned no body', status: 500 }, 500)
  }
  return result
}

export async function approveSticker(
  id: string,
  options?: ApiRequestOptions,
): Promise<AdminModerationActionResponse> {
  const result = await apiRequest<AdminModerationActionResponse>(
    `/api/admin/stickers/${encodeURIComponent(id)}/approve`,
    { method: 'POST' },
    options,
  )
  if (!result) {
    throw new ApiProblemError({ title: 'Approve returned no body', status: 500 }, 500)
  }
  return result
}

export async function rejectSticker(
  id: string,
  options?: ApiRequestOptions,
): Promise<AdminModerationActionResponse> {
  const result = await apiRequest<AdminModerationActionResponse>(
    `/api/admin/stickers/${encodeURIComponent(id)}/reject`,
    { method: 'POST' },
    options,
  )
  if (!result) {
    throw new ApiProblemError({ title: 'Reject returned no body', status: 500 }, 500)
  }
  return result
}

export type DeleteStickerResult =
  | { kind: 'no-content' }
  | { kind: 'accepted'; body: AdminModerationActionResponse }

export async function fetchAuthedImageObjectUrl(
  imagePath: string,
  options: ApiRequestOptions,
): Promise<string> {
  const response = await fetch(resolveApiUrl(imagePath), {
    method: 'GET',
    signal: options.signal,
    headers: buildHeaders(options.accessToken),
  })
  if (!response.ok) {
    throw new ApiProblemError(await readProblem(response), response.status)
  }
  const blob = await response.blob()
  return URL.createObjectURL(blob)
}

export async function deleteSticker(
  id: string,
  options?: ApiRequestOptions,
): Promise<DeleteStickerResult> {
  const response = await fetch(resolveApiUrl(`/api/admin/stickers/${encodeURIComponent(id)}`), {
    method: 'DELETE',
    signal: options?.signal,
    headers: buildHeaders(options?.accessToken),
  })

  if (response.status === 204) {
    if (!response.ok) {
      throw new ApiProblemError(await readProblem(response), response.status)
    }
    return { kind: 'no-content' }
  }

  if (!response.ok) {
    throw new ApiProblemError(await readProblem(response), response.status)
  }

  const body = await parseJsonBody<AdminModerationActionResponse>(response)
  return { kind: 'accepted', body }
}
