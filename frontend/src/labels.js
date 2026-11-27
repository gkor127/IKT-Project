// Magyar feliratok a backend által küldött kódokhoz

export const DEVICE_STATUS = {
  Available: 'Foglalható',
  UnderRepair: 'Javítás alatt',
  Retired: 'Kivezetve',
}

export const TICKET_STATUS = {
  New: 'Új',
  InProgress: 'Folyamatban',
  Resolved: 'Megoldva',
  Rejected: 'Elutasítva',
}

export const TICKET_PRIORITY = {
  Low: 'Alacsony',
  Medium: 'Közepes',
  High: 'Magas',
}

// Melyik állapotból hova lehet lépni (ugyanaz, mint a backendben)
export const NEXT_STATUS = {
  New: ['InProgress', 'Rejected'],
  InProgress: ['Resolved', 'Rejected'],
  Resolved: [],
  Rejected: [],
}

export const ROLES = ['Diák', 'Tanár', 'Admin']

export function formatDate(d) {
  return d ? new Date(d).toLocaleString('hu-HU', { dateStyle: 'short', timeStyle: 'short' }) : ''
}
