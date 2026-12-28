export type StickerModerationStatus = 'pending' | 'approved' | 'rejected' | 'deleted'

export type ImageCleanupStatus = 'not_requested' | 'pending' | 'completed'

export interface StickerMapItem {
  id: string
  latitude: number
  longitude: number
  imagePath: string
  createdAtUtc: string
}

export interface StickerMapResponse {
  items: StickerMapItem[]
  nextCursor: string | null
}

export interface AdminStickerItem {
  id: string
  latitude: number
  longitude: number
  status: StickerModerationStatus
  createdAtUtc: string
  reviewedAtUtc: string | null
  reviewedByUid: string | null
  imageAvailable: boolean
  imagePath?: string | null
}

export interface AdminStickerListResponse {
  items: AdminStickerItem[]
  nextCursor: string | null
}

export interface AdminModerationActionResponse {
  id: string
  status: StickerModerationStatus
  imageCleanupStatus: ImageCleanupStatus
}

export interface MapBounds {
  west: number
  south: number
  east: number
  north: number
}
