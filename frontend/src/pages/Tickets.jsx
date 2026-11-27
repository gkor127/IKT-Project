import { useEffect, useState } from 'react'
import { api } from '../api.js'

const STATUSZ = { New: 'Új', InProgress: 'Folyamatban', Resolved: 'Megoldva', Rejected: 'Elutasítva' }
const PRIORITAS = { Low: 'Alacsony', Medium: 'Közepes', High: 'Magas' }

// Melyik állapotból hova lehet lépni (ugyanaz, mint a backendben)
const KOVETKEZO = {
  New: ['InProgress', 'Rejected'],
  InProgress: ['Resolved', 'Rejected'],
  Resolved: [],
  Rejected: [],
}

export default function Tickets({ user }) {
  const [eszkozok, setEszkozok] = useState([])
  const [jegyek, setJegyek] = useState([])
  const [urlap, setUrlap] = useState({ deviceId: '', description: '', priority: 'Medium' })
  const [hiba, setHiba] = useState('')
  const admin = user.role === 'Admin'

  async function betoltes() {
    try {
      setJegyek(await api('/tickets'))
    } catch (err) {
      setHiba(err.message)
    }
  }

  useEffect(() => {
    api('/devices').then(setEszkozok)
    betoltes()
  }, [])

  async function bejelentes(e) {
    e.preventDefault()
    setHiba('')
    try {
      await api('/tickets', { method: 'POST', body: { ...urlap, deviceId: Number(urlap.deviceId) } })
      setUrlap({ deviceId: '', description: '', priority: 'Medium' })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function statuszValtas(id, status) {
    try {
      await api(`/tickets/${id}/status`, { method: 'PATCH', body: { status } })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  return (
    <section>
      <h2>Hibajegyek</h2>

      <form onSubmit={bejelentes} className="card">
        <h3>Hiba bejelentése</h3>
        <select value={urlap.deviceId} onChange={(e) => setUrlap({ ...urlap, deviceId: e.target.value })} required>
          <option value="">Melyik eszköz?</option>
          {eszkozok.map((d) => (
            <option key={d.id} value={d.id}>
              {d.name}
            </option>
          ))}
        </select>
        <textarea
          placeholder="Mi a hiba? (legalább 5 karakter)"
          value={urlap.description}
          onChange={(e) => setUrlap({ ...urlap, description: e.target.value })}
          required
          minLength={5}
        />
        <select value={urlap.priority} onChange={(e) => setUrlap({ ...urlap, priority: e.target.value })}>
          {Object.entries(PRIORITAS).map(([k, v]) => (
            <option key={k} value={k}>
              {v}
            </option>
          ))}
        </select>
        {hiba && <p className="error">{hiba}</p>}
        <button type="submit">Bejelentés</button>
      </form>

      <table>
        <thead>
          <tr>
            <th>#</th>
            <th>Eszköz</th>
            <th>Leírás</th>
            <th>Prioritás</th>
            <th>Státusz</th>
            <th>Bejelentő</th>
            {admin && <th>Művelet</th>}
          </tr>
        </thead>
        <tbody>
          {jegyek.map((t) => (
            <tr key={t.id}>
              <td>{t.id}</td>
              <td>{t.deviceName}</td>
              <td>{t.description}</td>
              <td>{PRIORITAS[t.priority]}</td>
              <td>
                <span className={`badge ${t.status}`}>{STATUSZ[t.status]}</span>
              </td>
              <td>{t.reporterName}</td>
              {admin && (
                <td>
                  {KOVETKEZO[t.status].map((s) => (
                    <button key={s} onClick={() => statuszValtas(t.id, s)}>
                      {STATUSZ[s]}
                    </button>
                  ))}
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
