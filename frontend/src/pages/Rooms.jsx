import { useCallback, useEffect, useState } from 'react'
import { api, isAdmin } from '../api.js'

const URES = { name: '', building: '', floor: 0, capacity: 0, isBookable: true }

export default function Rooms({ user }) {
  const [termek, setTermek] = useState([])
  const [urlap, setUrlap] = useState(URES)
  const [szerkesztettId, setSzerkesztettId] = useState(null)
  const [hiba, setHiba] = useState('')
  const admin = isAdmin(user)

  const betoltes = useCallback(async () => {
    try {
      setTermek(await api('/rooms'))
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
    const body = { ...urlap, floor: Number(urlap.floor), capacity: Number(urlap.capacity) }
    try {
      if (szerkesztettId) await api(`/rooms/${szerkesztettId}`, { method: 'PUT', body })
      else await api('/rooms', { method: 'POST', body })
      megse()
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function torles(id) {
    if (!window.confirm('Biztosan törlöd a termet? A foglalásai is törlődnek.')) return
    try {
      await api(`/rooms/${id}`, { method: 'DELETE' })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  return (
    <section>
      <h2>Termek</h2>
      {hiba && <p className="error">{hiba}</p>}

      <table>
        <thead>
          <tr>
            <th>Név</th>
            <th>Épület</th>
            <th>Emelet</th>
            <th>Férőhely</th>
            <th>Foglalható</th>
            {admin && <th></th>}
          </tr>
        </thead>
        <tbody>
          {termek.map((r) => (
            <tr key={r.id}>
              <td>{r.name}</td>
              <td>{r.building}</td>
              <td>{r.floor}</td>
              <td>{r.capacity}</td>
              <td>{r.isBookable ? 'igen' : 'nem'}</td>
              {admin && (
                <td className="actions">
                  <button
                    onClick={() => {
                      setSzerkesztettId(r.id)
                      setUrlap({ name: r.name, building: r.building, floor: r.floor, capacity: r.capacity, isBookable: r.isBookable })
                    }}
                  >
                    Szerkesztés
                  </button>
                  <button className="danger" onClick={() => torles(r.id)}>Törlés</button>
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>

      {admin && (
        <form onSubmit={mentes} className="card">
          <h3>{szerkesztettId ? 'Terem szerkesztése' : 'Új terem'}</h3>
          <input placeholder="Név / teremszám" value={urlap.name} onChange={(e) => setUrlap({ ...urlap, name: e.target.value })} required />
          <input placeholder="Épület" value={urlap.building} onChange={(e) => setUrlap({ ...urlap, building: e.target.value })} />
          <label>
            Emelet
            <input type="number" value={urlap.floor} onChange={(e) => setUrlap({ ...urlap, floor: e.target.value })} />
          </label>
          <label>
            Férőhely
            <input type="number" min="0" value={urlap.capacity} onChange={(e) => setUrlap({ ...urlap, capacity: e.target.value })} />
          </label>
          <label className="inline">
            <input type="checkbox" checked={urlap.isBookable} onChange={(e) => setUrlap({ ...urlap, isBookable: e.target.checked })} />
            Foglalható
          </label>
          <button type="submit">{szerkesztettId ? 'Mentés' : 'Hozzáadás'}</button>
          {szerkesztettId && (
            <button type="button" className="secondary" onClick={megse}>
              Mégse
            </button>
          )}
        </form>
      )}
    </section>
  )
}
