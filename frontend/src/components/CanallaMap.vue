<script setup lang="ts">
import L from 'leaflet'
import 'leaflet.markercluster'
import { onMounted, onUnmounted, ref, shallowRef } from 'vue'
import { environment } from '../config/environment'
import { applyLeafletDefaultIconFix } from '../lib/leafletIcons'
import { getApprovedStickers } from '../services/api'
import { fetchAndStoreStickers, readVisibleStickers } from '../services/stickerMapCache'
import type { StickerMapItem } from '../types/sticker'
import StickerImageModal from './StickerImageModal.vue'

const mapRoot = ref<HTMLElement | null>(null)
const mapInstance = shallowRef<L.Map | null>(null)
const clusterGroup = shallowRef<L.MarkerClusterGroup | null>(null)
const markerRegistry = new Map<string, L.Marker>()

const modalOpen = ref(false)
const selectedStickerId = ref<string | null>(null)
const selectedImagePath = ref<string | null>(null)

let fetchGeneration = 0
let activeAbort: AbortController | null = null
let resizeObserver: ResizeObserver | null = null

function onMapContainerResize(): void {
  const map = mapInstance.value
  if (!map) {
    return
  }
  map.invalidateSize()
}

const madridCenter: L.LatLngExpression = [40.4168, -3.7038]
const initialZoom = 12

function openStickerModal(sticker: StickerMapItem): void {
  selectedStickerId.value = sticker.id
  selectedImagePath.value = sticker.imagePath
  modalOpen.value = true
}

function closeModal(): void {
  modalOpen.value = false
  selectedStickerId.value = null
  selectedImagePath.value = null
}

function boundsFromMap(map: L.Map) {
  const bounds = map.getBounds()
  return {
    west: bounds.getWest(),
    south: bounds.getSouth(),
    east: bounds.getEast(),
    north: bounds.getNorth(),
  }
}

function applyMarkers(stickers: readonly StickerMapItem[]): void {
  const group = clusterGroup.value
  if (!group) {
    return
  }

  const collected = new Map(stickers.map((sticker) => [sticker.id, sticker]))

  for (const [id, sticker] of collected) {
    const existing = markerRegistry.get(id)
    if (existing) {
      existing.setLatLng([sticker.latitude, sticker.longitude])
      continue
    }
    const marker = L.marker([sticker.latitude, sticker.longitude])
    marker.on('click', () => openStickerModal(sticker))
    markerRegistry.set(id, marker)
    group.addLayer(marker)
  }

  for (const [id, marker] of markerRegistry) {
    if (!collected.has(id)) {
      group.removeLayer(marker)
      markerRegistry.delete(id)
      marker.off()
    }
  }
}

async function syncMarkersForViewport(map: L.Map): Promise<void> {
  const generation = ++fetchGeneration
  const viewport = boundsFromMap(map)
  const cached = readVisibleStickers(viewport)
  if (cached) {
    activeAbort?.abort()
    activeAbort = null
    if (generation !== fetchGeneration) {
      return
    }
    applyMarkers(cached)
    return
  }

  activeAbort?.abort()
  const controller = new AbortController()
  activeAbort = controller

  try {
    const items = await fetchAndStoreStickers(viewport, getApprovedStickers, controller.signal)
    if (generation !== fetchGeneration || controller.signal.aborted) {
      return
    }
    applyMarkers(items)
  } catch (err) {
    if (controller.signal.aborted || (err instanceof DOMException && err.name === 'AbortError')) {
      return
    }
    console.error('Failed to load approved stickers for map viewport.', err)
  }
}

function onViewportChange(): void {
  const map = mapInstance.value
  if (!map) {
    return
  }
  void syncMarkersForViewport(map)
}

onMounted(() => {
  if (!mapRoot.value) {
    return
  }

  applyLeafletDefaultIconFix()

  const map = L.map(mapRoot.value, {
    center: madridCenter,
    zoom: initialZoom,
  })
  mapInstance.value = map

  L.tileLayer(environment.mapTileUrlTemplate, {
    attribution: environment.mapTileAttribution,
    maxZoom: 19,
  }).addTo(map)

  const cluster = L.markerClusterGroup({
    chunkedLoading: true,
    removeOutsideVisibleBounds: true,
  })
  clusterGroup.value = cluster
  map.addLayer(cluster)

  map.on('moveend', onViewportChange)
  map.on('zoomend', onViewportChange)

  void syncMarkersForViewport(map)

  if (mapRoot.value) {
    resizeObserver = new ResizeObserver(() => {
      onMapContainerResize()
    })
    resizeObserver.observe(mapRoot.value)
  }
  window.addEventListener('orientationchange', onMapContainerResize)
})

onUnmounted(() => {
  resizeObserver?.disconnect()
  resizeObserver = null
  window.removeEventListener('orientationchange', onMapContainerResize)

  fetchGeneration += 1
  activeAbort?.abort()
  activeAbort = null

  const map = mapInstance.value
  if (map) {
    map.off('moveend', onViewportChange)
    map.off('zoomend', onViewportChange)
  }

  for (const marker of markerRegistry.values()) {
    marker.off()
  }
  markerRegistry.clear()

  clusterGroup.value?.clearLayers()
  clusterGroup.value = null

  map?.remove()
  mapInstance.value = null
})
</script>

<template>
  <div class="relative flex h-full w-full flex-col">
    <p
      class="shrink-0 px-4 pb-8 pt-2 text-center text-sm leading-relaxed text-slate-300 sm:px-0 sm:text-base">
      <b class="font-semibold text-slate-100">
        En este mapa podras ubicar los stickers pegados por canallas a lo largo y ancho de todo Madrid
      </b>
    </p>
    <div
      ref="mapRoot"
      class="min-h-[280px] w-full flex-1 rounded-none"
      role="application"
      aria-label="Mapa de canallas aprobadas en Madrid" />
      <StickerImageModal
        :open="modalOpen"
        :sticker-id="selectedStickerId"
        :image-path="selectedImagePath"
        @close="closeModal" />
  </div>
</template>
