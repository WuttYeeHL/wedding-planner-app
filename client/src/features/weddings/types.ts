// Mirror the API's wedding DTOs (WeddingPlanner.Application/Weddings). Keep them in step when those change.

/** The signed-in user's role in a wedding. The API sends enum names, not numbers. */
export type WeddingRole = 'Owner' | 'Partner' | 'Planner'

export interface CreateWeddingRequest {
  name: string
  /** A date with no time, "YYYY-MM-DD"; null when the couple has not picked one yet. */
  weddingDate: string | null
  /** In NZD. */
  totalBudget: number
}

/** One row in the "my weddings" list. */
export interface WeddingSummaryResponse {
  id: string
  name: string
  weddingDate: string | null
  myRole: WeddingRole
}

/** A wedding's details, as seen by one member. */
export interface WeddingResponse {
  id: string
  name: string
  weddingDate: string | null
  /** In NZD. */
  totalBudget: number
  createdAtUtc: string
  myRole: WeddingRole
}
