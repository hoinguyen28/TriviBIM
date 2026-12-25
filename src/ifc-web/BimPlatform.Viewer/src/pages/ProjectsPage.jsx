import { useState, useEffect } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../contexts/AuthContext'
import { projects } from '../api/bimApi'

export default function ProjectsPage() {
  const [list, setList] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [creating, setCreating] = useState(false)
  const [newName, setNewName] = useState('')
  const [newDesc, setNewDesc] = useState('')
  const { logout } = useAuth()
  const navigate = useNavigate()

  const load = async () => {
    try {
      const data = await projects.list()
      setList(data)
    } catch (err) {
      setError(err.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load() }, [])

  const handleDelete = async (e, id, name) => {
    e.stopPropagation()
    if (!window.confirm(`Xóa project "${name}"?\nHành động này không thể hoàn tác.`)) return
    try {
      await projects.delete(id)
      setList(prev => prev.filter(p => p.id !== id))
    } catch (err) {
      setError(err.message)
    }
  }

  const handleCreate = async (e) => {
    e.preventDefault()
    try {
      await projects.create(newName, newDesc)
      setNewName('')
      setNewDesc('')
      setCreating(false)
      load()
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <div style={{ maxWidth: 800, margin: '0 auto', padding: 24 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 24 }}>
        <h1 style={{ fontSize: 22, fontWeight: 700 }}>Projects</h1>
        <div style={{ display: 'flex', gap: 8 }}>
          <button onClick={() => setCreating(true)} style={btnPrimary}>+ New Project</button>
          <button onClick={() => navigate('/local-viewer')} style={btnSecondary}>📂 Quick View</button>
          <button onClick={() => { logout(); navigate('/login') }} style={btnSecondary}>Logout</button>
        </div>
      </div>

      {error && <div style={errorBox}>{error}</div>}

      {creating && (
        <form onSubmit={handleCreate} style={{ background: '#1f2937', borderRadius: 8, padding: 16, marginBottom: 16, display: 'flex', flexDirection: 'column', gap: 10 }}>
          <h3 style={{ fontSize: 14, fontWeight: 600 }}>New Project</h3>
          <input placeholder="Project name" required value={newName} onChange={e => setNewName(e.target.value)} style={inputStyle} />
          <input placeholder="Description (optional)" value={newDesc} onChange={e => setNewDesc(e.target.value)} style={inputStyle} />
          <div style={{ display: 'flex', gap: 8 }}>
            <button type="submit" style={btnPrimary}>Create</button>
            <button type="button" onClick={() => setCreating(false)} style={btnSecondary}>Cancel</button>
          </div>
        </form>
      )}

      {loading ? (
        <div style={{ color: '#6b7280', textAlign: 'center', paddingTop: 40 }}>Loading...</div>
      ) : list.length === 0 ? (
        <div style={{ color: '#6b7280', textAlign: 'center', paddingTop: 40 }}>No projects yet. Create one to get started.</div>
      ) : (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
          {list.map(p => (
            <div key={p.id}
              onClick={() => navigate(`/projects/${p.id}/files`)}
              style={{
                background: '#1f2937', borderRadius: 8, padding: '14px 16px',
                cursor: 'pointer', display: 'flex', justifyContent: 'space-between', alignItems: 'center',
                border: '1px solid transparent'
              }}
              onMouseEnter={e => e.currentTarget.style.borderColor = '#3b82f6'}
              onMouseLeave={e => e.currentTarget.style.borderColor = 'transparent'}
            >
              <div>
                <div style={{ fontWeight: 600 }}>{p.name}</div>
                {p.description && <div style={{ fontSize: 12, color: '#9ca3af', marginTop: 2 }}>{p.description}</div>}
              </div>
              <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
                <div style={{ fontSize: 12, color: '#6b7280' }}>{p.ifcFileCount} file{p.ifcFileCount !== 1 ? 's' : ''}</div>
                <button
                  onClick={(e) => handleDelete(e, p.id, p.name)}
                  style={btnDelete}
                >Delete</button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}

const btnPrimary = { background: '#2563eb', color: '#fff', border: 'none', borderRadius: 4, padding: '7px 14px', fontSize: 13, fontWeight: 600, cursor: 'pointer' }
const btnSecondary = { background: '#374151', color: '#e5e5e5', border: 'none', borderRadius: 4, padding: '7px 14px', fontSize: 13, cursor: 'pointer' }
const inputStyle = { background: '#374151', border: '1px solid #4b5563', borderRadius: 4, color: '#e5e5e5', padding: '7px 10px', fontSize: 13, outline: 'none', width: '100%' }
const errorBox = { background: '#7f1d1d', color: '#fca5a5', padding: '8px 12px', borderRadius: 4, fontSize: 13, marginBottom: 12 }
const btnDelete = { background: '#7f1d1d', color: '#fca5a5', border: 'none', borderRadius: 4, padding: '7px 14px', fontSize: 13, cursor: 'pointer' }
