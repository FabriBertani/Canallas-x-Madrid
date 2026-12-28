import { describe, expect, it } from 'vitest'
import { isValidWgs84Coordinates, validateImageFile } from './upload'

describe('upload types', () => {
  it('validates WGS84 coordinate ranges', () => {
    expect(isValidWgs84Coordinates({ latitude: 40, longitude: -3.7 })).toBe(true)
    expect(isValidWgs84Coordinates({ latitude: 91, longitude: 0 })).toBe(false)
    expect(isValidWgs84Coordinates({ latitude: 0, longitude: -181 })).toBe(false)
  })

  it('rejects disallowed MIME types', () => {
    const heic = new File([new Uint8Array([1])], 'x.heic', { type: 'image/heic' })
    expect(validateImageFile(heic)).toMatch(/Formato/)
  })
})
