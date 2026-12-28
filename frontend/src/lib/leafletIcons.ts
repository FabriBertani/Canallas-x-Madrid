import L from 'leaflet'
import markerIcon2x from 'leaflet/dist/images/marker-icon-2x.png'
import markerIcon from 'leaflet/dist/images/marker-icon.png'
import markerShadow from 'leaflet/dist/images/marker-shadow.png'

let applied = false

export function applyLeafletDefaultIconFix(): void {
  if (applied) {
    return
  }
  const iconDefault = L.Icon.Default.prototype as L.Icon.Default & {
    _getIconUrl?: string
  }
  delete iconDefault._getIconUrl
  L.Icon.Default.mergeOptions({
    iconUrl: markerIcon,
    iconRetinaUrl: markerIcon2x,
    shadowUrl: markerShadow,
  })
  applied = true
}
