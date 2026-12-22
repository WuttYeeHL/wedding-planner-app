import { afterEach, describe, expect, it, vi } from 'vitest'
import { formatDateOnly, formatNzd, formatTimeOnly } from './format'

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

describe('formatTimeOnly', () => {
  afterEach(() => {
    vi.unstubAllEnvs()
  })

  it('shows the time as hours and minutes with am or pm', () => {
    expect(formatTimeOnly('09:05:00')).toBe('9:05 am')
    expect(formatTimeOnly('14:30:00')).toBe('2:30 pm')
  })

  it('shows midnight and noon as 12 am and 12 pm', () => {
    expect(formatTimeOnly('00:00:00')).toBe('12:00 am')
    expect(formatTimeOnly('12:00:00')).toBe('12:00 pm')
  })

  it('accepts a time without seconds or with a fraction of a second', () => {
    expect(formatTimeOnly('14:30')).toBe('2:30 pm')
    expect(formatTimeOnly('14:30:15.5')).toBe('2:30 pm')
  })

  it('shows the same time in any browser time zone', () => {
    // A start time is local to the venue, so a guest browsing from Hawaii still sees the NZ time.
    vi.stubEnv('TZ', 'Pacific/Honolulu')

    expect(formatTimeOnly('14:30:00')).toBe('2:30 pm')
  })

  it('rejects a value that is not a time of day', () => {
    expect(() => formatTimeOnly('2:30 pm')).toThrow(RangeError)
    expect(() => formatTimeOnly('2027-03-20T14:30:00')).toThrow(RangeError)
    expect(() => formatTimeOnly('24:00:00')).toThrow(RangeError)
    expect(() => formatTimeOnly('14:60:00')).toThrow(RangeError)
  })
})
