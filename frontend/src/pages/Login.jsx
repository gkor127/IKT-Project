import { useState } from 'react'
import { api, setSession, getUser } from '../api.js'

export default function Login({ onLogin }) {
  const [email, setEmail] = useState('')
  const [jelszo, setJelszo] = useState('')
  const [hiba, setHiba] = useState('')

  async function bejelentkezes(e) {
    e.preventDefault()
    setHiba('')
    try {
      const data = await api('/auth/login', { method: 'POST', body: { email, password: jelszo } })
      setSession(data)
      onLogin(getUser())
    } catch (err) {
      setHiba(err.message)
    }
  }

  return (
    <div className="login">
      <form onSubmit={bejelentkezes} className="card">
        <h1>Eszközfoglaló</h1>
        <label>
          E-mail
          <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
        </label>
        <label>
          Jelszó
          <input type="password" value={jelszo} onChange={(e) => setJelszo(e.target.value)} required />
        </label>
        {hiba && <p className="error">{hiba}</p>}
        <button type="submit">Bejelentkezés</button>
      </form>
    </div>
  )
}
