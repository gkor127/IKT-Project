// Egyszerű segédfüggvények a backend API hívásához.
// A JWT tokent a localStorage-ban tároljuk.

const TOKEN_KEY = 'token'

export function getToken() {
  return localStorage.getItem(TOKEN_KEY)
}

export function setSession(data) {
  localStorage.setItem(TOKEN_KEY, data.token)
  localStorage.setItem('user', JSON.stringify({ name: data.name, role: data.role }))
}

export function getUser() {
  const raw = localStorage.getItem('user')
  return raw ? JSON.parse(raw) : null
}

export function logout() {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem('user')
}

export async function api(path, { method = 'GET', body } = {}) {
  const headers = { 'Content-Type': 'application/json' }
  const token = getToken()
  if (token) headers.Authorization = `Bearer ${token}`

  const res = await fetch(`/api${path}`, {
    method,
    headers,
    body: body ? JSON.stringify(body) : undefined,
  })

  if (res.status === 401) {
    logout()
    window.location.reload()
    return
  }

  if (!res.ok) {
    let message = `Hiba történt (${res.status})`
    try {
      const data = await res.json()
      message = data.message || data.title || message
    } catch {
      // nincs JSON válasz
    }
    throw new Error(message)
  }

  if (res.status === 204) return null
  const text = await res.text()
  return text ? JSON.parse(text) : null
}
