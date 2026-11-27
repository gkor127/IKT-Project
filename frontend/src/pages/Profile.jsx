import { useState } from 'react'
import { api } from '../api.js'

// Saját jelszó módosítása
export default function Profile({ user }) {
  const [urlap, setUrlap] = useState({ oldPassword: '', newPassword: '', ujra: '' })
  const [hiba, setHiba] = useState('')
  const [siker, setSiker] = useState('')

  async function mentes(e) {
    e.preventDefault()
    setHiba('')
    setSiker('')
    if (urlap.newPassword !== urlap.ujra) {
      setHiba('A két új jelszó nem egyezik.')
      return
    }
    try {
      await api('/auth/change-password', {
        method: 'POST',
        body: { oldPassword: urlap.oldPassword, newPassword: urlap.newPassword },
      })
      setSiker('A jelszó megváltozott.')
      setUrlap({ oldPassword: '', newPassword: '', ujra: '' })
    } catch (err) {
      setHiba(err.message)
    }
  }

  return (
    <section>
      <h2>Profil</h2>
      <p>
        {user.fullName} – {user.role}
      </p>
      <form onSubmit={mentes} className="card">
        <h3>Jelszó módosítása</h3>
        <input type="password" placeholder="Jelenlegi jelszó" value={urlap.oldPassword} onChange={(e) => setUrlap({ ...urlap, oldPassword: e.target.value })} required />
        <input type="password" placeholder="Új jelszó (min. 8 karakter)" minLength={8} value={urlap.newPassword} onChange={(e) => setUrlap({ ...urlap, newPassword: e.target.value })} required />
        <input type="password" placeholder="Új jelszó újra" value={urlap.ujra} onChange={(e) => setUrlap({ ...urlap, ujra: e.target.value })} required />
        {hiba && <p className="error">{hiba}</p>}
        {siker && <p className="success">{siker}</p>}
        <button type="submit">Mentés</button>
      </form>
    </section>
  )
}
