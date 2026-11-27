import { useState } from 'react'
import { getUser, logout } from './api.js'
import Login from './pages/Login.jsx'
import Devices from './pages/Devices.jsx'
import Bookings from './pages/Bookings.jsx'
import Tickets from './pages/Tickets.jsx'

const ROLE_NEVEK = { Student: 'Diák', Teacher: 'Tanár', Admin: 'Rendszergazda' }

export default function App() {
  const [user, setUser] = useState(getUser())
  const [oldal, setOldal] = useState('devices')

  if (!user) return <Login onLogin={setUser} />

  const kilepes = () => {
    logout()
    setUser(null)
  }

  return (
    <div className="app">
      <header>
        <h1>Eszközfoglaló</h1>
        <nav>
          <button className={oldal === 'devices' ? 'active' : ''} onClick={() => setOldal('devices')}>Eszközök</button>
          <button className={oldal === 'bookings' ? 'active' : ''} onClick={() => setOldal('bookings')}>Foglalások</button>
          <button className={oldal === 'tickets' ? 'active' : ''} onClick={() => setOldal('tickets')}>Hibajegyek</button>
        </nav>
        <div className="user">
          {user.name} ({ROLE_NEVEK[user.role]})
          <button onClick={kilepes}>Kilépés</button>
        </div>
      </header>

      <main>
        {oldal === 'devices' && <Devices user={user} />}
        {oldal === 'bookings' && <Bookings user={user} />}
        {oldal === 'tickets' && <Tickets user={user} />}
      </main>
    </div>
  )
}
