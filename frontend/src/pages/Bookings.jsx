import { useCallback, useEffect, useState } from 'react'
import { api, isAdmin } from '../api.js'
import { formatDate } from '../labels.js'
import BookingCalendar from './BookingCalendar.jsx'

const URES = { tipus: 'device', targetId: '', start: '', end: '', note: '' }

// Date -> "YYYY-MM-DDTHH:mm" (helyi idő) a datetime-local mezőhöz
function helyiIdo(d) {
  const p = (n) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}`
}

export default function Bookings({ user }) {
  const [eszkozok, setEszkozok] = useState([])
  const [termek, setTermek] = useState([])
  const [foglalasok, setFoglalasok] = useState([])
  const [csakSajat, setCsakSajat] = useState(false)
  const [urlap, setUrlap] = useState(URES)
  const [hiba, setHiba] = useState('')
  const [siker, setSiker] = useState('')
  const [nezet, setNezet] = useState('naptar')
  const [frissites, setFrissites] = useState(0)
  const diak = user.role === 'Diák'

  const betoltes = useCallback(async () => {
    try {
      setFoglalasok(await api(`/bookings?mine=${csakSajat}`))
      setFrissites((n) => n + 1)
    } catch (err) {
      setHiba(err.message)
    }
  }, [csakSajat])

  useEffect(() => {
    Promise.all([api('/devices?status=Available'), api('/rooms')])
      .then(([d, r]) => {
        setEszkozok(diak ? d.filter((x) => x.studentBookable) : d)
        setTermek(r.filter((x) => x.isBookable))
      })
      .catch((err) => setHiba(err.message))
  }, [diak])

  useEffect(() => {
    betoltes()
  }, [betoltes])

  async function foglalas(e) {
    e.preventDefault()
    setHiba('')
    setSiker('')
    const id = Number(urlap.targetId)
    try {
      await api('/bookings', {
        method: 'POST',
        body: {
          deviceId: urlap.tipus === 'device' ? id : null,
          roomId: urlap.tipus === 'room' ? id : null,
          startTime: new Date(urlap.start).toISOString(),
          endTime: new Date(urlap.end).toISOString(),
          note: urlap.note || null,
        },
      })
      setSiker('Sikeres foglalás!')
      setUrlap({ ...URES, tipus: urlap.tipus })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function lemondas(id) {
    if (!window.confirm('Biztosan lemondod a foglalást?')) return
    try {
      await api(`/bookings/${id}`, { method: 'DELETE' })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  const celpontok = urlap.tipus === 'device' ? eszkozok : termek
  const szuro = urlap.targetId
    ? urlap.tipus === 'device'
      ? { deviceId: urlap.targetId }
      : { roomId: urlap.targetId }
    : null

  return (
    <section>
      <h2>Foglalások</h2>

      <form onSubmit={foglalas} className="card">
        <h3>Új foglalás</h3>
        {!diak && (
          <div className="toggle">
            <label className="inline">
              <input type="radio" checked={urlap.tipus === 'device'} onChange={() => setUrlap({ ...urlap, tipus: 'device', targetId: '' })} />
              Eszköz
            </label>
            <label className="inline">
              <input type="radio" checked={urlap.tipus === 'room'} onChange={() => setUrlap({ ...urlap, tipus: 'room', targetId: '' })} />
              Terem
            </label>
          </div>
        )}
        <select value={urlap.targetId} onChange={(e) => setUrlap({ ...urlap, targetId: e.target.value })} required>
          <option value="">{urlap.tipus === 'device' ? 'Válassz eszközt…' : 'Válassz termet…'}</option>
          {celpontok.map((x) => (
            <option key={x.id} value={x.id}>
              {urlap.tipus === 'device' ? `${x.name}${x.roomName ? ` (${x.roomName})` : ''}` : `${x.name} – ${x.building}, ${x.capacity} fő`}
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

      <div className="toggle">
        <button className={nezet === 'naptar' ? '' : 'secondary'} onClick={() => setNezet('naptar')}>
          Naptár
        </button>
        <button className={nezet === 'lista' ? '' : 'secondary'} onClick={() => setNezet('lista')}>
          Lista
        </button>
      </div>

      {nezet === 'naptar' && (
        <>
          <p className="muted">
            {szuro ? 'A kiválasztott eszköz/terem foglalásai látszanak.' : 'Minden foglalás látszik. Válassz eszközt/termet a szűréshez.'}{' '}
            Húzással kijelölhetsz egy időszakot az új foglaláshoz.
          </p>
          <BookingCalendar
            szuro={szuro}
            frissites={frissites}
            onError={setHiba}
            onSelect={(start, end) => setUrlap((u) => ({ ...u, start: helyiIdo(start), end: helyiIdo(end) }))}
          />
        </>
      )}

      {nezet === 'lista' && (
        <>
        <label className="inline">
          <input type="checkbox" checked={csakSajat} onChange={(e) => setCsakSajat(e.target.checked)} />
          Csak a saját foglalásaim
        </label>

        <table>
          <thead>
            <tr>
              <th>Mit</th>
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
                <td>{b.targetName}</td>
                <td>{formatDate(b.startTime)}</td>
                <td>{formatDate(b.endTime)}</td>
                <td>{b.userName}</td>
                <td>{b.note}</td>
                <td>
                  {(b.userName === user.fullName || isAdmin(user)) && (
                    <button className="danger" onClick={() => lemondas(b.id)}>Lemondás</button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        </>
      )}
    </section>
  )
}
