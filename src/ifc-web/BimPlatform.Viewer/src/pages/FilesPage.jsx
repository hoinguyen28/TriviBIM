import { useState, useEffect, useRef } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import { projects, ifcFiles } from '../api/bimApi'
import StatusBadge from '../components/StatusBadge'

export default function FilesPage() {
  const { projectId } = useParams()
  const navigate = useNavigate()
  const [project, setProject] = useState(null)
  const [list, setList] = useState([])
  const [loading, setLoading] = useState(true)
  const [uploading, setUploading] = useState(false)
  const [error, setError] = useState('')
  const fileInputRef = useRef()
  const pollRefs = useRef({})

  const load = async () => {
    try {
      const [proj, files] = await Promise.all([
        projects.get(projectId),
        ifcFiles.list(projectId)
      ])
      setProject(proj)
      setList(files)
      files.forEach(f => {
        if (f.status === 'Parsing' || f.status === 'Uploaded') startPolling(f.id)
      })
    } catch (err) {
      setError(err.message)
    } finally {
      setLoading(false)
    }
  }

  const startPolling = (fileId) => {
    if (pollRefs.current[fileId]) return
    pollRefs.current[fileId] = setInterval(async () => {
      try {
        const updated = await ifcFiles.get(projectId, fileId)
        setList(prev => prev.map(f => f.id === fileId ? updated : f))
        if (updated.status === 'Parsed' || updated.status === 'Failed') {
          clearInterval(pollRefs.current[fileId])
          delete pollRefs.current[fileId]
        }
      } catch {}
    }, 3000)
  }

  useEffect(() => {
    load()
    return () => Object.values(pollRefs.current).forEach(clearInterval)
  }, [projectId])

  const handleUpload = async (e) => {
    const file = e.target.files[0]
    if (!file) return
    setUploading(true)
    setError('')
    try {
      const created = await ifcFiles.upload(projectId, file)
      setList(prev => [created, ...prev])
      startPolling(created.id)
    } catch (err) {
      setError(err.message)
    } finally {
      setUploading(false)
      fileInputRef.current.value = ''
    }
  }

  const handleDelete = async (fileId) => {
    if (!confirm('Delete this file?')) return
    try {
      await ifcFiles.delete(projectId, fileId)
      clearInterval(pollRefs.current[fileId])
      delete pollRefs.current[fileId]
      setList(prev => prev.filter(f => f.id !== fileId))
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <div style={{ maxWidth: 900, margin: '0 auto', padding: 24 }}>
      <div style={{ display: 'flex', alignItems: 'center', gap: 12, marginBottom: 24 }}>
        <button onClick={() => navigate('/projects')} style={btnSecondary}>← Projects</button>
        <h1 style={{ fontSize: 20, fontWeight: 700 }}>{project?.name ?? '...'}</h1>
      </div>

      {error && <div style={errorBox}>{error}</div>}

      <div style={{ marginBottom: 16 }}>
        <input
          ref={fileInputRef} type="file" accept=".ifc"
          onChange={handleUpload} style={{ display: 'none' }}
        />
        <button onClick={() => fileInputRef.current.click()} disabled={uploading} style={btnPrimary}>
          {uploading ? 'Uploading...' : '+ Upload IFC File'}
        </button>
      </div>

      {loading ? (
        <div style={{ color: '#6b7280', textAlign: 'center', paddingTop: 40 }}>Loading...</div>
      ) : list.length === 0 ? (
        <div style={{ color: '#6b7280', textAlign: 'center', paddingTop: 40 }}>No IFC files yet. Upload one to get started.</div>
      ) : (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
          {list.map(f => (
            <div key={f.id} style={{ background: '#1f2937', borderRadius: 8, padding: '12px 16px' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                  <StatusBadge status={f.status} />
                  <div>
                    <div style={{ fontWeight: 600, fontSize: 14 }}>{f.originalFileName}</div>
                    <div style={{ fontSize: 11, color: '#9ca3af' }}>{f.sizeHumanReadable}</div>
                  </div>
                </div>
                <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                  {f.status === 'Parsed' && (
                    <button onClick={() => navigate(`/viewer/${f.id}`, { state: { projectId } })} style={btnPrimary}>
                      View 3D
                    </button>
                  )}
                  {(f.status === 'Parsing' || f.status === 'Uploaded') && (
                    <span style={{ fontSize: 12, color: '#f59e0b' }}>Processing...</span>
                  )}
                  <button onClick={() => handleDelete(f.id)} style={btnDanger}>Delete</button>
                </div>
              </div>
              {f.status === 'Failed' && f.parseErrorMessage && (
                <div style={{ marginTop: 8, fontSize: 12, color: '#fca5a5', background: '#7f1d1d', padding: '6px 10px', borderRadius: 4 }}>
                  {f.parseErrorMessage}
                </div>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  )
}

const btnPrimary = { background: '#2563eb', color: '#fff', border: 'none', borderRadius: 4, padding: '6px 12px', fontSize: 13, fontWeight: 600, cursor: 'pointer' }
const btnSecondary = { background: '#374151', color: '#e5e5e5', border: 'none', borderRadius: 4, padding: '6px 12px', fontSize: 13, cursor: 'pointer' }
const btnDanger = { background: '#7f1d1d', color: '#fca5a5', border: 'none', borderRadius: 4, padding: '6px 12px', fontSize: 13, cursor: 'pointer' }
const errorBox = { background: '#7f1d1d', color: '#fca5a5', padding: '8px 12px', borderRadius: 4, fontSize: 13, marginBottom: 12 }
