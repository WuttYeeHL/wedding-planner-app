/**
 * Stores the signed-in user's JWT in localStorage, so a page refresh or a new tab stays signed in.
 * Trade-off: a script injected through an XSS bug could read it. React escapes output by default
 * and the token expires after 60 minutes, which limits the risk. An httpOnly cookie is the later upgrade.
 */

const storageKey = 'weddingPlanner.auth'

/** The API's TokenResponse, as it is stored. */
export interface StoredToken {
  accessToken: string
  expiresAtUtc: string
}

type Listener = () => void

const listeners = new Set<Listener>()

/** The access token, or null when signed out or when the token has expired. */
export function getAccessToken(now: number = Date.now()): string | null {
  const stored = readStoredToken()
  if (stored === null) {
    return null
  }

  // No side effects here (such as removing the expired token): this runs during render
  // once the auth provider reads it, and notifying listeners mid-render is not allowed.
  return Date.parse(stored.expiresAtUtc) > now ? stored.accessToken : null
}

export function setAccessToken(token: StoredToken): void {
  localStorage.setItem(storageKey, JSON.stringify(token))
  notifyListeners()
}

export function clearAccessToken(): void {
  if (localStorage.getItem(storageKey) === null) {
    return
  }

  localStorage.removeItem(storageKey)
  notifyListeners()
}

/**
 * Calls the listener whenever the token changes, in this tab or another one
 * (signing out in one tab signs out every tab). Returns a function that unsubscribes.
 */
export function subscribeToAccessToken(listener: Listener): () => void {
  listeners.add(listener)

  const onStorage = (event: StorageEvent) => {
    if (event.key === storageKey || event.key === null) {
      listener()
    }
  }
  window.addEventListener('storage', onStorage)

  return () => {
    listeners.delete(listener)
    window.removeEventListener('storage', onStorage)
  }
}

function notifyListeners(): void {
  for (const listener of listeners) {
    listener()
  }
}

function readStoredToken(): StoredToken | null {
  const raw = localStorage.getItem(storageKey)
  if (raw === null) {
    return null
  }

  try {
    const value: unknown = JSON.parse(raw)
    return isStoredToken(value) ? value : null
  } catch {
    // Not valid JSON (for example edited by hand): treat it as signed out.
    return null
  }
}

function isStoredToken(value: unknown): value is StoredToken {
  return (
    typeof value === 'object' &&
    value !== null &&
    'accessToken' in value &&
    typeof value.accessToken === 'string' &&
    'expiresAtUtc' in value &&
    typeof value.expiresAtUtc === 'string'
  )
}
