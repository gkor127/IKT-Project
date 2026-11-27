import { useCallback, useEffect, useState } from 'react'
import { api } from '../api.js'
import { ROLES, formatDate } from '../labels.js'

const URES = { email: '', fullName: '', password: '', role: 'Diák', isActive: true }

export default function Users() {
  const [felhasznalok, setFelhasznalok] = useState([])
  const [urlap, setUrlap] = useState(URES)
  const [szerkesztettId, setSzerkesztettId] = useState(null)
  const [hiba, setHiba] = useState('')
  const [siker, setSiker] = useState('')

  const betoltes = useCallback(async () => {
    try {
      setFelhasznalok(await api('/users'))
    } catch (err) {
      setHiba(err.message)
    }
  }, [])

  useEffect(() => {
    betoltes()
  }, [betoltes])

  function megse() {
    setSzerkesztettId(null)
    setUrlap(URES)
  }

  async function mentes(e) {
    e.preventDefault()
    setHiba('')
    setSiker('')
    try {
      if (szerkesztettId) {
        await api(`/users/${szerkesztettId}`, {
          method: 'PUT',
          body: { fullName: urlap.fullName, role: urlap.role, isActive: urlap.isActive, newPassword: urlap.password || null },
        })
        setSiker('Mentve.')
      } else {
        await api('/users', {
          method: 'POST',
          body: { email: urlap.email, fullName: urlap.fullName, password: urlap.password, role: urlap.role },
        })
        setSiker('Felhasználó létrehozva.')
      }
      megse()
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function torles(id) {
    if (!window.confirm('Biztosan törlöd a felhasználót?')) return
    setHiba('')
    try {
      await api(`/users/${id}`, { method: 'DELETE' })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  return (
    <section>
      <h2>Felhasználók</h2>
      {hiba && <p className="error">{hiba}</p>}
      {siker && <p className="success">{siker}</p>}

      <table>
        <thead>
          <tr>
            <th>Név</th>
            <th>E-mail</th>
            <th>Szerepkör</th>
            <th>Állapot</th>
            <th>Létrehozva</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {felhasznalok.map((u) => (
            <tr key={u.id} className={u.isActive ? '' : 'inactive'}>
              <td>{u.fullName}</td>
              <td>{u.email}</td>
              <td>{u.role}</td>
              <td>{u.isActive ? 'aktív' : 'letiltva'}</td>
              <td>{formatDate(u.createdAt)}</td>
              <td className="actions">
                <button
                  onClick={() => {
                    setSzerkesztettId(u.id)
                    setUrlap({ email: u.email, fullName: u.fullName, password: '', role: u.role, isActive: u.isActive })
                  }}
                >
                  Szerkesztés
                </button>
                <button className="danger" onClick={() => torles(u.id)}>Törlés</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <form onSubmit={mentes} className="card">
        <h3>{szerkesztettId ? 'Felhasználó szerkesztése' : 'Új felhasználó'}</h3>
        <input
          type="email"
          placeholder="E-mail"
          value={urlap.email}
          onChange={(e) => setUrlap({ ...urlap, email: e.target.value })}
          required
          disabled={!!szerkesztettId}
        />
        <input placeholder="Teljes név" value={urlap.fullName} onChange={(e) => setUrlap({ ...urlap, fullName: e.target.value })} required />
        <input
          type="password"
          placeholder={szerkesztettId ? 'Új jelszó (üresen hagyva nem változik)' : 'Jelszó (min. 8 karakter)'}
          value={urlap.password}
          onChange={(e) => setUrlap({ ...urlap, password: e.target.value })}
          required={!szerkesztettId}
          minLength={8}
        />
        <select value={urlap.role} onChange={(e) => setUrlap({ ...urlap, role: e.target.value })}>
          {ROLES.map((r) => (
            <option key={r} value={r}>
              {r}
            </option>
          ))}
        </select>
        {szerkesztettId && (
          <label className="inline">
            <input type="checkbox" checked={urlap.isActive} onChange={(e) => setUrlap({ ...urlap, isActive: e.target.checked })} />
            Aktív
          </label>
        )}
        <button type="submit">{szerkesztettId ? 'Mentés' : 'Létrehozás'}</button>
        {szerkesztettId && (
          <button type="button" className="secondary" onClick={megse}>
            Mégse
          </button>
        )}
      </form>
    </section>
  )
}
