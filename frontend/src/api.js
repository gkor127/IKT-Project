// Egyszerű segédfüggvények a backend API hívásához.
// A JWT tokent a localStorage-ban tároljuk.

const TOKEN_KEY = 'token'

export function getToken() {
  return localStorage.getItem(TOKEN_KEY)
}

export function setSession(data) {
  localStorage.setItem(TOKEN_KEY, data.token)
  localStorage.setItem('user', JSON.stringify({ fullName: data.fullName, role: data.role }))
}

export function getUser() {
  try {
    const raw = localStorage.getItem('user')
    return raw ? JSON.parse(raw) : null
  } catch {
    return null
  }
}

export function logout() {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem('user')
}

export const isAdmin = (user) => user?.role === 'Admin'

// body lehet sima objektum (JSON-ként megy) vagy FormData (fájlfeltöltés).
// blob: true esetén a választ Blob-ként adja vissza (pl. képhez).
export async function api(path, { method = 'GET', body, blob = false } = {}) {
  const isForm = body instanceof FormData
  const headers = isForm ? {} : { 'Content-Type': 'application/json' }
  const token = getToken()
  if (token) headers.Authorization = `Bearer ${token}`

  const res = await fetch(`/api${path}`, {
    method,
    headers,
    body: body ? (isForm ? body : JSON.stringify(body)) : undefined,
  })

  if (res.status === 401 && path !== '/auth/login') {
    logout()
    window.location.reload()
    return
  }

  if (!res.ok) {
    let message = `Hiba történt (${res.status})`
    try {
      const data = await res.json()
      // Validációs hibák (ASP.NET ProblemDetails) összefűzése
      if (data.errors) message = Object.values(data.errors).flat().join(' ')
      else message = data.message || data.title || message
    } catch {
      // nincs JSON válasz
    }
    throw new Error(message)
  }

  if (res.status === 204) return null
  if (blob) return res.blob()
  const text = await res.text()
  return text ? JSON.parse(text) : null
}

export const MAX_PHOTO_BYTES = 5 * 1024 * 1024

export function uploadPhoto(ticketId, file) {
  if (file.size > MAX_PHOTO_BYTES) return Promise.reject(new Error('A fotó legfeljebb 5 MB lehet.'))
  const form = new FormData()
  form.append('file', file)
  return api(`/tickets/${ticketId}/photo`, { method: 'POST', body: form })
}
