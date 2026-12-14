// Formatting for showing values to the user. The app is for New Zealand weddings, so the locale is en-NZ.

const nzdFormatter = new Intl.NumberFormat('en-NZ', { style: 'currency', currency: 'NZD' })

// timeZone UTC: the Date built in formatDateOnly is midnight UTC, so formatting it in UTC
// shows that same calendar day wherever the browser is.
const dateOnlyFormatter = new Intl.DateTimeFormat('en-NZ', { dateStyle: 'long', timeZone: 'UTC' })

const dateOnlyPattern = /^(\d{4})-(\d{2})-(\d{2})$/

/** An amount in New Zealand dollars, for example 1234.5 → "$1,234.50". */
export function formatNzd(amount: number): string {
  return nzdFormatter.format(amount)
}

/**
 * A date with no time (a C# DateOnly, sent as "YYYY-MM-DD"), for example "2027-03-20" → "20 March 2027".
 *
 * It does not use new Date("2027-03-20"): that is midnight UTC, which a browser behind UTC
 * (for example in Hawaii) shows as 19 March.
 */
export function formatDateOnly(value: string): string {
  const match = dateOnlyPattern.exec(value)
  if (match === null) {
    throw new RangeError(`Expected a date as YYYY-MM-DD, got "${value}".`)
  }

  const [, year, month, day] = match
  const date = new Date(Date.UTC(Number(year), Number(month) - 1, Number(day)))

  return dateOnlyFormatter.format(date)
}
