import { useState, useEffect, useCallback, useRef } from 'react'
import { useParams, useNavigate, useLocation } from 'react-router-dom'
import IfcViewer from '../viewer/IfcViewer'
import ViewerToolbar from '../viewer/ViewerToolbar'
import { useViewerTools } from '../viewer/useViewerTools'
import PropertiesPanel from '../components/PropertiesPanel'
import { ifcModels, ifcElements } from '../api/bimApi'

export default function ViewerPage() {
  const { ifcFileId } = useParams()
  const navigate = useNavigate()
  const location = useLocation()
  const projectId = location.state?.projectId

  const viewerRef = useRef(null)

  // Model info
  const [model, setModel] = useState(null)
  const [modelID, setModelID] = useState(null)

  // Element list
  const [elements, setElements] = useState([])
  const [totalCount, setTotalCount] = useState(0)
  const [page, setPage] = useState(1)
  const [filters, setFilters] = useState({ type: '', storey: '', search: '' })
  const [selectedElement, setSelectedElement] = useState(null)
  const [loadingElements, setLoadingElements] = useState(false)

  const { toolbar } = useViewerTools(viewerRef, modelID)

  useEffect(() => {
    ifcModels.get(ifcFileId).then(setModel).catch(console.error)
  }, [ifcFileId])

  useEffect(() => {
    loadElements()
  }, [ifcFileId, filters, page])

  const loadElements = async () => {
    setLoadingElements(true)
    try {
      const result = await ifcModels.getElements(ifcFileId, { ...filters, page, pageSize: 50 })
      setElements(result.items ?? result)
      setTotalCount(result.totalCount ?? 0)
    } catch (err) {
      console.error(err)
    } finally {
      setLoadingElements(false)
    }
  }

  const handleElementPicked = useCallback(async (globalId) => {
    try {
      const result = await ifcModels.getElements(ifcFileId, { globalId, pageSize: 1 })
      const found = (result.items ?? result)[0]
      if (!found) return
      const detail = await ifcElements.getDetail(found.id)
      setSelectedElement(detail)
    } catch (err) { console.error('[ViewerPage] handleElementPicked error:', err) }
  }, [ifcFileId])

  const handleElementClick = async (element) => {
    try {
      const detail = await ifcElements.getDetail(element.id)
      setSelectedElement(detail)
    } catch {}
  }

  const filterInput = {
    background: '#374151', border: '1px solid #4b5563', borderRadius: 4,
    color: '#e5e5e5', padding: '5px 8px', fontSize: 12, outline: 'none', width: '100%',
  }

  return (
    <div style={{ display: 'flex', height: '100vh', flexDirection: 'column' }}>
      {/* Topbar */}
      <div style={{ background: '#1f2937', padding: '8px 16px', display: 'flex', alignItems: 'center', gap: 12, flexShrink: 0 }}>
        <button onClick={() => navigate(-1)} style={{ background: '#374151', color: '#e5e5e5', border: 'none', borderRadius: 4, padding: '5px 10px', fontSize: 12, cursor: 'pointer' }}>
          ← Back
        </button>
        <span style={{ fontWeight: 600, fontSize: 14 }}>
          {model ? `${model.buildingName ?? model.projectName ?? 'Model'} — ${model.elementCount} elements` : 'Loading model...'}
        </span>
      </div>

      {/* Main area */}
      <div style={{ display: 'flex', flex: 1, overflow: 'hidden' }}>
        {/* 3D Canvas + Toolbar */}
        <div style={{ flex: 1, position: 'relative' }}>
          <IfcViewer
            ref={viewerRef}
            ifcFileId={ifcFileId}
            projectId={projectId}
            onElementPicked={handleElementPicked}
            onLoaded={(mID) => setModelID(mID)}
          />
          {modelID !== null && <ViewerToolbar showFloorPlans {...toolbar} />}
        </div>

        {/* Sidebar */}
        <div style={{ width: 300, background: '#1f2937', display: 'flex', flexDirection: 'column', overflow: 'hidden', borderLeft: '1px solid #374151' }}>
          {/* Filters */}
          <div style={{ padding: 10, borderBottom: '1px solid #374151', display: 'flex', flexDirection: 'column', gap: 6 }}>
            <input placeholder="Search name..." style={filterInput}
              value={filters.search} onChange={e => { setFilters(f => ({ ...f, search: e.target.value })); setPage(1) }} />
            <input placeholder="Type (e.g. Wall)" style={filterInput}
              value={filters.type} onChange={e => { setFilters(f => ({ ...f, type: e.target.value })); setPage(1) }} />
            <input placeholder="Storey" style={filterInput}
              value={filters.storey} onChange={e => { setFilters(f => ({ ...f, storey: e.target.value })); setPage(1) }} />
          </div>

          {/* Element list */}
          <div style={{ flex: 1, overflowY: 'auto', minHeight: 0 }}>
            {loadingElements ? (
              <div style={{ padding: 12, color: '#6b7280', fontSize: 12 }}>Loading...</div>
            ) : elements.map(el => (
              <div key={el.id} onClick={() => handleElementClick(el)}
                style={{
                  padding: '7px 10px', cursor: 'pointer', borderBottom: '1px solid #374151', fontSize: 12,
                  background: selectedElement?.id === el.id ? '#1d4ed8' : 'transparent',
                }}
                onMouseEnter={e => { if (selectedElement?.id !== el.id) e.currentTarget.style.background = '#374151' }}
                onMouseLeave={e => { if (selectedElement?.id !== el.id) e.currentTarget.style.background = 'transparent' }}
              >
                <div style={{ fontWeight: 500 }}>{el.name}</div>
                <div style={{ color: '#9ca3af', fontSize: 11 }}>{el.ifcType} · {el.storeyName ?? '—'}</div>
              </div>
            ))}
            {totalCount > 50 && (
              <div style={{ padding: 8, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <button disabled={page === 1} onClick={() => setPage(p => p - 1)} style={{ background: '#374151', color: '#e5e5e5', border: 'none', borderRadius: 4, padding: '4px 8px', fontSize: 11, cursor: 'pointer' }}>‹ Prev</button>
                <span style={{ fontSize: 11, color: '#6b7280' }}>Page {page}</span>
                <button disabled={page * 50 >= totalCount} onClick={() => setPage(p => p + 1)} style={{ background: '#374151', color: '#e5e5e5', border: 'none', borderRadius: 4, padding: '4px 8px', fontSize: 11, cursor: 'pointer' }}>Next ›</button>
              </div>
            )}
          </div>

          {/* Properties */}
          <div style={{ borderTop: '1px solid #374151', maxHeight: '40%', overflowY: 'auto', display: 'flex', flexDirection: 'column' }}>
            <div style={{ padding: '6px 10px', fontSize: 11, fontWeight: 700, color: '#6b7280', textTransform: 'uppercase', letterSpacing: 1 }}>
              Properties
            </div>
            <PropertiesPanel element={selectedElement} />
          </div>
        </div>
      </div>
    </div>
  )
}
