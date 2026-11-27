import { useState } from 'react'
import { getUser, logout } from './api.js'
import Login from './pages/Login.jsx'
import Devices from './pages/Devices.jsx'
import Rooms from './pages/Rooms.jsx'
import Bookings from './pages/Bookings.jsx'
import Tickets from './pages/Tickets.jsx'
import Users from './pages/Users.jsx'
import Profile from './pages/Profile.jsx'
import Stats from './pages/Stats.jsx'

const OLDALAK = [
  { id: 'bookings', cim: 'Foglalások', komponens: Bookings },
  { id: 'devices', cim: 'Eszközök', komponens: Devices },
  { id: 'rooms', cim: 'Termek', komponens: Rooms },
  { id: 'tickets', cim: 'Hibajegyek', komponens: Tickets },
  { id: 'users', cim: 'Felhasználók', komponens: Users, csakAdmin: true },
  { id: 'stats', cim: 'Statisztika', komponens: Stats, csakAdmin: true },
  { id: 'profile', cim: 'Profil', komponens: Profile },
]

export default function App() {
  const [user, setUser] = useState(getUser())
  const [oldal, setOldal] = useState('bookings')

  if (!user) return <Login onLogin={setUser} />

  const lathato = OLDALAK.filter((o) => !o.csakAdmin || user.role === 'Admin')
  const Aktualis = (lathato.find((o) => o.id === oldal) ?? lathato[0]).komponens

  return (
    <div className="app">
      <header>
        <h1>Eszközfoglaló</h1>
        <nav>
          {lathato.map((o) => (
            <button key={o.id} className={oldal === o.id ? 'active' : ''} onClick={() => setOldal(o.id)}>
              {o.cim}
            </button>
          ))}
        </nav>
        <div className="user">
          {user.fullName} ({user.role})
          <button
            className="secondary"
            onClick={() => {
              logout()
              setUser(null)
            }}
          >
            Kilépés
          </button>
        </div>
      </header>

      <main>
        <Aktualis user={user} />
      </main>
    </div>
  )
}
