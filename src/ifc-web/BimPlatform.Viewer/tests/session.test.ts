import { describe, expect, it } from 'vitest'
import { returnAddress } from '../src/features/session/returnAddress'

describe('address after signing in', () => {
  it('is the page that was asked for', () => {
    expect(returnAddress({ from: '/projects/1/members' })).toBe('/projects/1/members')
  })

  it.each([
    null, {}, { from: 5 }, { from: 'https://example.com' }, { from: '//example.com' }, { from: '/\\example.com' },
    { from: '/login' }, { from: '/login?x=1' }, { from: 'javascript:alert(1)' },
  ])('is the project list for %j', (state) => {
    expect(returnAddress(state)).toBe('/projects')
  })
})
