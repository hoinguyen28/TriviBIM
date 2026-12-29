import { expect, it } from 'vitest'
import { formatSize } from '../src/shared/format/format'

it.each([
  [0, '0 B'], [999, '999 B'], [1000, '1 KB'], [12_345, '12.3 KB'], [999_949, '999.9 KB'], [999_950, '1 MB'], [106_400_000, '106.4 MB'],
])('writes %d bytes as %s', (bytes, text) => {
  expect(formatSize(bytes, 'en')).toBe(text)
})

it('uses the decimal comma in Vietnamese', () => {
  expect(formatSize(12_345, 'vi')).toBe('12,3 KB')
})
