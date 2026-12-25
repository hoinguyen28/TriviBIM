import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../contexts/AuthContext'

export default function LoginPage() {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const { login } = useAuth()
  const navigate = useNavigate()

  const handleSubmit = async (e) => {
    e.preventDefault()
    setError('')
    setLoading(true)
    try {
      await login(username, password)
      navigate('/projects', { replace: true })
    } catch (err) {
      setError(err.message || 'Login failed')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div style={{
      display: 'flex', alignItems: 'center', justifyContent: 'center',
      height: '100%', background: '#111'
    }}>
      <form onSubmit={handleSubmit} style={{
        background: '#1f2937', padding: 32, borderRadius: 8,
        width: 360, display: 'flex', flexDirection: 'column', gap: 16
      }}>
        <h1 style={{ fontSize: 20, fontWeight: 700, textAlign: 'center' }}>BimPlatform</h1>

        {error && (
          <div style={{ background: '#7f1d1d', color: '#fca5a5', padding: '8px 12px', borderRadius: 4, fontSize: 13 }}>
            {error}
          </div>
        )}

        <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 13 }}>
          Username
          <input
            value={username} onChange={e => setUsername(e.target.value)}
            required autoFocus
            style={inputStyle}
          />
        </label>

        <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 13 }}>
          Password
          <input
            type="password" value={password} onChange={e => setPassword(e.target.value)}
            required
            style={inputStyle}
          />
        </label>

        <button type="submit" disabled={loading} style={btnStyle}>
          {loading ? 'Logging in...' : 'Login'}
        </button>
      </form>
    </div>
  )
}

const inputStyle = {
  background: '#374151', border: '1px solid #4b5563', borderRadius: 4,
  color: '#e5e5e5', padding: '8px 10px', fontSize: 14, outline: 'none'
}

const btnStyle = {
  background: '#2563eb', color: '#fff', border: 'none', borderRadius: 4,
  padding: '10px 0', fontSize: 14, fontWeight: 600, cursor: 'pointer'
}
