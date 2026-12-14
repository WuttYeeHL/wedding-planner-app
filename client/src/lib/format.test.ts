import { afterEach, describe, expect, it, vi } from 'vitest'
import { formatDateOnly, formatNzd } from './format'

describe('formatNzd', () => {
  it('shows dollars with thousands separators and cents', () => {
    expect(formatNzd(1234.5)).toBe('$1,234.50')
    expect(formatNzd(25000)).toBe('$25,000.00')
  })

  it('shows zero as $0.00', () => {
    expect(formatNzd(0)).toBe('$0.00')
  })
})

describe('formatDateOnly', () => {
  afterEach(() => {
    vi.unstubAllEnvs()
  })

  it('shows the date as day, month name and year', () => {
    expect(formatDateOnly('2027-03-20')).toBe('20 March 2027')
  })

  it('shows the same day in a time zone behind UTC', () => {
    // Node applies a change to TZ straight away. With new Date('2027-03-20') this would show 19 March.
    vi.stubEnv('TZ', 'Pacific/Honolulu')

    expect(formatDateOnly('2027-03-20')).toBe('20 March 2027')
  })

  it('rejects a value that is not YYYY-MM-DD', () => {
    expect(() => formatDateOnly('20/03/2027')).toThrow(RangeError)
    expect(() => formatDateOnly('2027-03-20T00:00:00Z')).toThrow(RangeError)
  })
})
