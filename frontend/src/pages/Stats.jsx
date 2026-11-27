import { useEffect, useState } from 'react'
import { api } from '../api.js'
import { DEVICE_STATUS, TICKET_PRIORITY } from '../labels.js'

// Egyszerű vízszintes oszlopdiagram, külső könyvtár nélkül
function Oszlopok({ cim, elemek, felirat = (x) => x }) {
  const max = Math.max(1, ...elemek.map((e) => e.count))
  return (
    <div className="card stat-list">
      <h3>{cim}</h3>
      {elemek.length === 0 && <p className="muted">Nincs adat.</p>}
      {elemek.map((e) => (
        <div key={e.name} className="bar-row">
          <span className="bar-label">{felirat(e.name)}</span>
          <span className="bar" style={{ width: `${(e.count / max) * 100}%` }} />
          <span className="bar-value">{e.count}</span>
        </div>
      ))}
    </div>
  )
}

export default function Stats() {
  const [napok, setNapok] = useState(30)
  const [adat, setAdat] = useState(null)
  const [hiba, setHiba] = useState('')

  useEffect(() => {
    api(`/stats?days=${napok}`).then(setAdat).catch((err) => setHiba(err.message))
  }, [napok])

  if (!adat) return <p>{hiba || 'Betöltés…'}</p>

  const kartyak = [
    ['Eszközök', adat.deviceCount],
    ['Termek', adat.roomCount],
    ['Aktív felhasználók', adat.userCount],
    ['Foglalás a következő 7 napban', adat.activeBookingsNext7Days],
    ['Nyitott hibajegyek', adat.openTickets],
    ['Átlagos megoldási idő', adat.avgResolveHours == null ? '–' : `${adat.avgResolveHours} óra`],
  ]

  return (
    <section>
      <h2>Statisztika</h2>
      <label>
        Időszak:{' '}
        <select className="narrow" value={napok} onChange={(e) => setNapok(Number(e.target.value))}>
          <option value={7}>utolsó 7 nap</option>
          <option value={30}>utolsó 30 nap</option>
          <option value={90}>utolsó 90 nap</option>
          <option value={365}>utolsó 1 év</option>
        </select>
      </label>

      <div className="tiles">
        {kartyak.map(([cim, ertek]) => (
          <div key={cim} className="tile">
            <div className="tile-value">{ertek}</div>
            <div className="muted">{cim}</div>
          </div>
        ))}
      </div>

      <div className="grid2">
        <Oszlopok cim="Legtöbbet foglalt eszközök" elemek={adat.mostBookedDevices} />
        <Oszlopok cim="Legtöbb hibajegy eszközönként" elemek={adat.mostFaultyDevices} />
        <Oszlopok cim="Eszközök állapota" elemek={adat.devicesByStatus} felirat={(k) => DEVICE_STATUS[k] ?? k} />
        <Oszlopok cim="Nyitott jegyek prioritás szerint" elemek={adat.openTicketsByPriority} felirat={(k) => TICKET_PRIORITY[k] ?? k} />
      </div>
    </section>
  )
}
