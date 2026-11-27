import { useEffect, useState } from 'react'
import { api } from '../api.js'

// TODO: később naptárnézet (pl. FullCalendar)
function formaz(datum) {
  return new Date(datum).toLocaleString('hu-HU', { dateStyle: 'short', timeStyle: 'short' })
}

export default function Bookings({ user }) {
  const [eszkozok, setEszkozok] = useState([])
  const [foglalasok, setFoglalasok] = useState([])
  const [csakSajat, setCsakSajat] = useState(false)
  const [urlap, setUrlap] = useState({ deviceId: '', start: '', end: '', note: '' })
  const [hiba, setHiba] = useState('')
  const [siker, setSiker] = useState('')

  async function betoltes() {
    try {
      setFoglalasok(await api(`/bookings?mine=${csakSajat}`))
    } catch (err) {
      setHiba(err.message)
    }
  }

  useEffect(() => {
    api('/devices').then((d) => setEszkozok(d.filter((x) => x.isAvailable)))
  }, [])

  useEffect(() => {
    betoltes()
  }, [csakSajat])

  async function foglalas(e) {
    e.preventDefault()
    setHiba('')
    setSiker('')
    try {
      await api('/bookings', {
        method: 'POST',
        body: {
          deviceId: Number(urlap.deviceId),
          start: new Date(urlap.start).toISOString(),
          end: new Date(urlap.end).toISOString(),
          note: urlap.note || null,
        },
      })
      setSiker('Sikeres foglalás!')
      setUrlap({ deviceId: '', start: '', end: '', note: '' })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function lemondas(id) {
    if (!confirm('Biztosan lemondod a foglalást?')) return
    try {
      await api(`/bookings/${id}`, { method: 'DELETE' })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  return (
    <section>
      <h2>Foglalások</h2>

      <form onSubmit={foglalas} className="card">
        <h3>Új foglalás</h3>
        <select value={urlap.deviceId} onChange={(e) => setUrlap({ ...urlap, deviceId: e.target.value })} required>
          <option value="">Válassz eszközt…</option>
          {eszkozok.map((d) => (
            <option key={d.id} value={d.id}>
              {d.name} ({d.location})
            </option>
          ))}
        </select>
        <label>
          Kezdés
          <input type="datetime-local" value={urlap.start} onChange={(e) => setUrlap({ ...urlap, start: e.target.value })} required />
        </label>
        <label>
          Vége
          <input type="datetime-local" value={urlap.end} onChange={(e) => setUrlap({ ...urlap, end: e.target.value })} required />
        </label>
        <input placeholder="Megjegyzés (nem kötelező)" value={urlap.note} onChange={(e) => setUrlap({ ...urlap, note: e.target.value })} />
        {hiba && <p className="error">{hiba}</p>}
        {siker && <p className="success">{siker}</p>}
        <button type="submit">Foglalás</button>
      </form>

      <label className="inline">
        <input type="checkbox" checked={csakSajat} onChange={(e) => setCsakSajat(e.target.checked)} />
        Csak a saját foglalásaim
      </label>

      <table>
        <thead>
          <tr>
            <th>Eszköz</th>
            <th>Kezdés</th>
            <th>Vége</th>
            <th>Foglaló</th>
            <th>Megjegyzés</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {foglalasok.map((b) => (
            <tr key={b.id}>
              <td>{b.deviceName}</td>
              <td>{formaz(b.start)}</td>
              <td>{formaz(b.end)}</td>
              <td>{b.userName}</td>
              <td>{b.note}</td>
              <td>
                {(b.userName === user.name || user.role === 'Admin') && (
                  <button className="danger" onClick={() => lemondas(b.id)}>Lemondás</button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
