// Formatting for showing values to the user. The app is for New Zealand weddings, so the locale is en-NZ.

const nzdFormatter = new Intl.NumberFormat('en-NZ', { style: 'currency', currency: 'NZD' })

// timeZone UTC: the Date built in formatDateOnly is midnight UTC, so formatting it in UTC
// shows that same calendar day wherever the browser is.
const dateOnlyFormatter = new Intl.DateTimeFormat('en-NZ', { dateStyle: 'long', timeZone: 'UTC' })

// Same idea as dateOnlyFormatter: the Date built in formatTimeOnly is that time in UTC, so formatting it in UTC
// shows the same clock time wherever the browser is.
const timeOnlyFormatter = new Intl.DateTimeFormat('en-NZ', { timeStyle: 'short', timeZone: 'UTC' })

const dateOnlyPattern = /^(\d{4})-(\d{2})-(\d{2})$/

// "HH:mm", "HH:mm:ss" or "HH:mm:ss.fffffff": the API sends a C# TimeOnly as "HH:mm:ss",
// with a fraction only when there is one, and a time input gives "HH:mm".
const timeOnlyPattern = /^(\d{2}):(\d{2})(?::\d{2}(?:\.\d+)?)?$/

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

/**
 * A time of day with no date or time zone (a C# TimeOnly, sent as "HH:mm:ss"), for example "14:30:00" → "2:30 pm".
 * Event start times are local times at the venue, so they are shown as they are, never converted
 * to the browser's time zone. Seconds are not shown.
 */
export function formatTimeOnly(value: string): string {
  const match = timeOnlyPattern.exec(value)
  if (match === null) {
    throw new RangeError(`Expected a time as HH:mm or HH:mm:ss, got "${value}".`)
  }

  const hours = Number(match[1])
  const minutes = Number(match[2])
  // Without this, Date.UTC would quietly roll "25:00" over to 1:00 am.
  if (hours > 23 || minutes > 59) {
    throw new RangeError(`Expected a time as HH:mm or HH:mm:ss, got "${value}".`)
  }

  // Any fixed day works: only the time part is shown.
  const date = new Date(Date.UTC(1970, 0, 1, hours, minutes))

  return timeOnlyFormatter.format(date)
}
