import { http, HttpResponse } from 'msw'
import type { WeddingResponse, WeddingSummaryResponse } from '../features/weddings/types'
import { server } from './server'

export const testWedding: WeddingResponse = {
  id: '3b1e7c52-0000-4000-8000-000000000001',
  name: 'Aroha & Tom',
  weddingDate: '2027-03-20',
  totalBudget: 25000,
  createdAtUtc: '2026-12-01T09:30:00Z',
  myRole: 'Owner',
}

/** testWedding as a row in the weddings list. */
export const testWeddingSummary: WeddingSummaryResponse = {
  id: testWedding.id,
  name: testWedding.name,
  weddingDate: testWedding.weddingDate,
  myRole: testWedding.myRole,
}

/** Answers GET /api/weddings with these weddings (none by default). */
export function serveTestWeddings(weddings: WeddingSummaryResponse[] = []): void {
  server.use(http.get('/api/weddings', () => HttpResponse.json(weddings)))
}
