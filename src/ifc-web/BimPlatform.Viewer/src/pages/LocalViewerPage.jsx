import { useCallback, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import IfcViewer from '../viewer/IfcViewer'
import ViewerToolbar from '../viewer/ViewerToolbar'
import { useViewerTools } from '../viewer/useViewerTools'
import { NotIfcError } from '../viewer/engine/loadModel'
import { clearCache } from '../viewer/engine/modelCache'
import { findPath } from '../viewer/engine/modelData'
import ModelTree from '../components/ModelTree'
import PropertiesPanel from '../components/PropertiesPanel'
import { setLang, useI18n } from '../i18n'
import { isStatic } from '../mode'

const NO_PATH = []
const button = { background: '#374151', color: '#e5e5e5', border: 'none', borderRadius: 4, padding: '5px 10px', fontSize: 12, cursor: 'pointer' }
const heading = { padding: '8px 10px', fontSize: 12, fontWeight: 700, color: '#9ca3af', borderBottom: '1px solid #374151' }

function nodeByKey(nodes, key) {
  for (const node of nodes) {
    if (node.key === key) return node
    if (key.startsWith(node.key)) {
      const found = nodeByKey(node.children, key)
      if (found) return found
    }
  }
  return null
}

function storeyOf(tree, path) {
  return path.slice(0, -1).map(key => nodeByKey(tree, key)).find(node => node?.category === 'IFCBUILDINGSTOREY')?.label ?? null
}

export default function LocalViewerPage() {
  const { lang, t } = useI18n()
  const navigate = useNavigate()
  const inputRef = useRef(null)
  const viewerRef = useRef(null)
  const pickRef = useRef(0)

  const [file, setFile] = useState(null)
  const [status, setStatus] = useState('idle') // idle | loading | loaded | error
  const [progress, setProgress] = useState(0)
  const [message, setMessage] = useState('')
  const [tree, setTree] = useState([])
  const [path, setPath] = useState(NO_PATH)
  const [selection, setSelection] = useState({ count: 0, details: null })
  const { toolbar, reset } = useViewerTools(viewerRef, 0)

  const openFile = (selected) => {
    if (!selected) return
    if (!/\.ifc$/i.test(selected.name)) {
      setMessage(t('notIfc'))
      return
    }
    reset()
    setTree([])
    setPath(NO_PATH)
    setSelection({ count: 0, details: null })
    setProgress(0)
    setMessage('')
    setStatus('loading')
    setFile(selected)
  }

  const close = () => {
    setFile(null)
    setStatus('idle')
    setMessage('')
  }

  const showDetails = useCallback(async (localId, storey) => {
    const request = ++pickRef.current
    const details = localId === null ? null : await viewerRef.current?.getDetails(localId, storey, {
      attributes: t('sectionAttributes'), type: t('sectionType'), materials: t('sectionMaterials'),
    })
    // A slower answer for an earlier pick must not replace the current one.
    if (request === pickRef.current) setSelection({ count: localId === null ? 0 : 1, details })
  }, [t])

  const handleItemPicked = (localId) => {
    const found = localId === null ? NO_PATH : findPath(tree, localId)
    setPath(found)
    showDetails(localId, storeyOf(tree, found))
  }

  const handleTreeSelect = (node) => {
    setPath([node.key])
    viewerRef.current?.select(node.ids)
    if (node.localId === null) {
      pickRef.current++
      setSelection({ count: node.ids.length, details: null })
    } else {
      showDetails(node.localId, storeyOf(tree, findPath(tree, node.localId)))
    }
  }

  const handleLoaded = async (_modelID, { fromCache }) => {
    setStatus('loaded')
    setMessage(t(fromCache ? 'loadedFromCache' : 'loaded'))
    setTree(await viewerRef.current?.getTree() ?? [])
  }

  const handleError = (err) => {
    setStatus('error')
    setMessage(err instanceof NotIfcError ? t('notIfc') : `${t('loadError')}: ${err?.message ?? ''}`)
  }

  const drop = {
    onDragOver: e => e.preventDefault(),
    onDrop: e => { e.preventDefault(); openFile(e.dataTransfer.files[0]) },
  }
  const fileInput = (
    <input
      ref={inputRef} type="file" accept=".ifc,.IFC" style={{ display: 'none' }}
      onChange={e => { openFile(e.target.files[0]); e.target.value = '' }}
    />
  )
  const langButton = (
    <button style={button} onClick={() => setLang(lang === 'vi' ? 'en' : 'vi')}>{lang === 'vi' ? 'English' : 'Tiếng Việt'}</button>
  )

  if (!file) {
    return (
      <div {...drop} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', height: '100vh', gap: 20, padding: 16 }}>
        <h1 style={{ fontSize: 20 }}>{t('title')}</h1>
        <button
          onClick={() => inputRef.current.click()}
          style={{ border: '2px dashed #6b7280', borderRadius: 12, padding: '48px 64px', background: 'none', color: '#e5e5e5', cursor: 'pointer', maxWidth: '100%' }}
        >
          <div style={{ fontSize: 15, marginBottom: 8 }}>{t('dropHere')}</div>
          <div style={{ fontSize: 12, color: '#9ca3af' }}>{t('dropNote')}</div>
        </button>
        {fileInput}
        {message && <div role="alert" style={{ fontSize: 13, color: '#f87171' }}>{message}</div>}
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', justifyContent: 'center' }}>
          {!isStatic && <button style={button} onClick={() => navigate('/projects')}>{t('back')}</button>}
          {langButton}
          <button style={button} onClick={async e => { const target = e.currentTarget; await clearCache(); target.textContent = t('cacheCleared') }}>
            {t('clearCache')}
          </button>
        </div>
      </div>
    )
  }

  return (
    <div {...drop} style={{ display: 'flex', height: '100vh', flexDirection: 'column' }}>
      <div style={{ background: '#1f2937', padding: '8px 12px', display: 'flex', alignItems: 'center', gap: 10, flexShrink: 0 }}>
        <span title={file.name} style={{ fontWeight: 600, fontSize: 14, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{file.name}</span>
        <span role="status" style={{ fontSize: 12, whiteSpace: 'nowrap', color: status === 'error' ? '#f87171' : '#9ca3af' }}>
          {status === 'loading' ? `${t('loading')} ${Math.round(progress * 100)}%` : message}
        </span>
        <div style={{ marginLeft: 'auto', display: 'flex', gap: 8, flexShrink: 0 }}>
          {status === 'loading' && <button style={button} onClick={close}>{t('cancel')}</button>}
          <button style={button} onClick={() => inputRef.current.click()}>{t('openAnother')}</button>
          {langButton}
          {fileInput}
        </div>
      </div>

      <div style={{ flex: 1, display: 'flex', minHeight: 0 }}>
        <aside style={{ width: 280, background: '#1f2937', display: 'flex', flexDirection: 'column', minHeight: 0 }}>
          <div style={heading}>{t('tree')}</div>
          {tree.length > 0 && (
            <ModelTree
              nodes={tree} selectedKey={path.at(-1) ?? null} reveal={path}
              onSelect={handleTreeSelect} onZoom={node => viewerRef.current?.fit(node.ids)}
            />
          )}
        </aside>

        <main style={{ flex: 1, position: 'relative', minWidth: 0 }}>
          <IfcViewer
            ref={viewerRef}
            localFile={file}
            onItemPicked={handleItemPicked}
            onProgress={setProgress}
            onLoaded={handleLoaded}
            onError={handleError}
          />
          {status === 'loaded' && <ViewerToolbar showFloorPlans {...toolbar} />}
        </main>

        <aside style={{ width: 300, background: '#1f2937', display: 'flex', flexDirection: 'column', minHeight: 0 }}>
          <div style={heading}>{t('properties')}</div>
          {selection.count > 1
            ? <div style={{ padding: 12, fontSize: 13 }}>{selection.count} {t('selectedCount')}</div>
            : <PropertiesPanel element={selection.details} emptyText={t('pickHint')} />}
        </aside>
      </div>
    </div>
  )
}
