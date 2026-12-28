import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useGeolocation } from './useGeolocation'
import type { Wgs84Coordinates } from '../types/upload'

describe('useGeolocation', () => {
  beforeEach(() => {
    Object.defineProperty(navigator, 'geolocation', {
      configurable: true,
      writable: true,
      value: {
        getCurrentPosition: vi.fn(),
      },
    })
  })

  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('reports unsupported when navigator.geolocation is missing', async () => {
    Object.defineProperty(navigator, 'geolocation', {
      value: undefined,
      configurable: true,
    })

    const geo = useGeolocation()
    await geo.requestLocation()

    expect(geo.error.value?.code).toBe('unsupported')
    expect(geo.coordinates.value).toBeNull()
  })

  it('keeps manual coordinates when a later request is denied', async () => {
    const manual: Wgs84Coordinates = { latitude: 40.42, longitude: -3.7 }
    const geo = useGeolocation()
    geo.coordinates.value = manual

    vi.mocked(navigator.geolocation.getCurrentPosition).mockImplementation((_ok, error) => {
      error?.({
        code: 1,
        message: 'denied',
        PERMISSION_DENIED: 1,
        POSITION_UNAVAILABLE: 2,
        TIMEOUT: 3,
      } as GeolocationPositionError)
    })

    await geo.requestLocation()

    expect(geo.error.value?.code).toBe('permission_denied')
    expect(geo.coordinates.value).toEqual(manual)
  })

  it('stores coordinates on success', async () => {
    const geo = useGeolocation()

    vi.mocked(navigator.geolocation.getCurrentPosition).mockImplementation((success) => {
      const position = {
        coords: {
          latitude: 40.41,
          longitude: -3.71,
          accuracy: 5,
          altitude: null,
          altitudeAccuracy: null,
          heading: null,
          speed: null,
          toJSON() {
            return { latitude: 40.41, longitude: -3.71, accuracy: 5 }
          },
        },
        timestamp: Date.now(),
        toJSON() {
          return { timestamp: this.timestamp, coords: this.coords.toJSON() }
        },
      } satisfies GeolocationPosition
      success?.(position)
    })

    await geo.requestLocation()
    expect(geo.coordinates.value).toEqual({ latitude: 40.41, longitude: -3.71 })
    expect(geo.error.value).toBeNull()
  })
})
