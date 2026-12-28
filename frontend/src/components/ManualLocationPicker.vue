<script setup lang="ts">
import L from 'leaflet'
import { onMounted, onUnmounted, ref, shallowRef, watch } from 'vue'
import { environment } from '../config/environment'
import { applyLeafletDefaultIconFix } from '../lib/leafletIcons'
import { isValidWgs84Coordinates, type Wgs84Coordinates } from '../types/upload'

const props = defineProps<{
  modelValue: Wgs84Coordinates | null
}>()

const emit = defineEmits<{
  'update:modelValue': [value: Wgs84Coordinates]
}>()

const mapRoot = ref<HTMLElement | null>(null)
const mapInstance = shallowRef<L.Map | null>(null)
const marker = shallowRef<L.Marker | null>(null)

const madridCenter: L.LatLngExpression = [40.4168, -3.7038]
const initialZoom = 13

function emitCoords(latlng: L.LatLng): void {
  const value = { latitude: latlng.lat, longitude: latlng.lng }
  if (!isValidWgs84Coordinates(value)) {
    return
  }
  emit('update:modelValue', value)
}

function ensureMarkerAt(latitude: number, longitude: number, map: L.Map): void {
  const latlng = L.latLng(latitude, longitude)
  if (marker.value) {
    marker.value.setLatLng(latlng)
    return
  }
  const nextMarker = L.marker(latlng, { draggable: true })
  nextMarker.on('dragend', () => {
    const pos = nextMarker.getLatLng()
    emitCoords(pos)
  })
  marker.value = nextMarker
  map.addLayer(nextMarker)
}

function onMapClick(event: L.LeafletMouseEvent): void {
  const map = mapInstance.value
  if (map) {
    ensureMarkerAt(event.latlng.lat, event.latlng.lng, map)
  }
  emitCoords(event.latlng)
}

watch(
  () => props.modelValue,
  (value) => {
    const map = mapInstance.value
    if (!map || !value || !isValidWgs84Coordinates(value)) {
      return
    }
    ensureMarkerAt(value.latitude, value.longitude, map)
    marker.value?.setLatLng([value.latitude, value.longitude])
  },
)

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

  map.on('click', onMapClick)

  if (props.modelValue && isValidWgs84Coordinates(props.modelValue)) {
    ensureMarkerAt(props.modelValue.latitude, props.modelValue.longitude, map)
  }
})

onUnmounted(() => {
  const map = mapInstance.value
  map?.off('click', onMapClick)
  marker.value?.off()
  marker.value = null
  map?.remove()
  mapInstance.value = null
})
</script>

<template>
  <section class="space-y-3">
    <div>
      <h2 class="text-lg font-medium text-white">Ubicación manual</h2>
      <p class="mt-1 text-sm text-slate-400">
        Toca el mapa o arrastra el marcador para indicar dónde viste la canalla.
      </p>
    </div>
    <div
      ref="mapRoot"
      class="h-56 w-full overflow-hidden rounded-lg border border-slate-700"
      role="application"
      aria-label="Mapa para elegir ubicación manualmente" />
    <p v-if="modelValue" class="text-sm text-slate-300">
      {{ modelValue.latitude.toFixed(5) }}, {{ modelValue.longitude.toFixed(5) }}
    </p>
    <p v-else class="text-sm text-amber-300">Selecciona un punto en el mapa para continuar.</p>
  </section>
</template>
