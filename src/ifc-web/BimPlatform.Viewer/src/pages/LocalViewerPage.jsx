import { useCallback, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import IfcViewer from '../viewer/IfcViewer'
import ViewerToolbar from '../viewer/ViewerToolbar'
import { useViewerTools } from '../viewer/useViewerTools'
import { NotIfcError } from '../viewer/engine/loadModel'
import { clearCache } from '../viewer/engine/modelCache'
import { findPath } from '../viewer/engine/modelData'
import ModelTree from '../components/ModelTree'
import PropertiesPanel from '../components/PropertiesPanel'
import { useI18n } from '../i18n'
import { Alert } from '../shared/ui/Alert'
import { Button } from '../shared/ui/Button'
import { LanguageButton } from '../shared/ui/LanguageButton'
import { PageHeader } from '../shared/ui/PageHeader'
import { useLoad } from '../shared/hooks/useLoad'
import { usePageTitle } from '../shared/hooks/usePageTitle'
import { isStatic } from '../mode'

const NO_PATH = []
const NOTHING_SELECTED = { count: 0, element: null }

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
  const { t } = useI18n()
  const inputRef = useRef(null)
  const viewerRef = useRef(null)

  const [file, setFile] = useState(null)
  const [status, setStatus] = useState('idle') // idle | loading | loaded | error
  const [progress, setProgress] = useState(0)
  const [problem, setProblem] = useState(null)
  const [fromCache, setFromCache] = useState(false)
  const [cacheCleared, setCacheCleared] = useState(false)
  const [tree, setTree] = useState([])
  const [path, setPath] = useState(NO_PATH)
  const [selection, setSelection] = useState(NOTHING_SELECTED)
  usePageTitle(t('title'))
  // Loaded again after a change of the language, because the names of the sections are texts of this application.
  const { data: details } = useLoad(useCallback(async () => selection.element && await viewerRef.current?.getDetails(
    selection.element.localId, selection.element.storey,
    { attributes: t('sectionAttributes'), type: t('sectionType'), materials: t('sectionMaterials') },
  ), [selection.element, t]), { keepData: true })
  const { toolbar, reset } = useViewerTools(viewerRef, 0)

  const openFile = (selected) => {
    if (!selected) return
    if (!/\.ifc$/i.test(selected.name)) {
      setProblem('notIfc')
      return
    }
    reset()
    setTree([])
    setPath(NO_PATH)
    setSelection(NOTHING_SELECTED)
    setProgress(0)
    setProblem(null)
    setCacheCleared(false)
    setStatus('loading')
    setFile(selected)
  }

  const close = () => {
    setFile(null)
    setStatus('idle')
    setProblem(null)
  }

  const handleItemPicked = (localId) => {
    const found = localId === null ? NO_PATH : findPath(tree, localId)
    setPath(found)
    setSelection(localId === null ? NOTHING_SELECTED : { count: 1, element: { localId, storey: storeyOf(tree, found) } })
  }

  const handleTreeSelect = (node) => {
    setPath([node.key])
    viewerRef.current?.select(node.ids)
    setSelection({
      count: node.localId === null ? node.ids.length : 1,
      element: node.localId === null ? null : { localId: node.localId, storey: storeyOf(tree, findPath(tree, node.localId)) },
    })
  }

  const handleLoaded = async (_modelID, loaded) => {
    setStatus('loaded')
    setFromCache(loaded.fromCache)
    setTree(await viewerRef.current?.getTree() ?? [])
  }

  const handleError = (err) => {
    setStatus('error')
    setProblem(err instanceof NotIfcError ? 'notIfc' : 'loadError')
  }

  const drop = {
    onDragOver: e => e.preventDefault(),
    onDrop: e => { e.preventDefault(); openFile(e.dataTransfer.files[0]) },
  }
  const fileInput = (
    <input
      ref={inputRef} type="file" accept=".ifc" aria-label={t('chooseFile')} hidden
      onChange={e => { openFile(e.target.files[0]); e.target.value = '' }}
    />
  )
  const choose = () => inputRef.current.click()

  if (!file) {
    return (
      <main {...drop} className="page narrow">
        <PageHeader title={t('title')}><LanguageButton /></PageHeader>
        <button type="button" className="drop-zone" onClick={choose}>
          <span>{t('dropHere')}</span>
          <span className="hint">{t('dropNote')}</span>
        </button>
        {fileInput}
        <Alert text={problem} />
        <div className="actions">
          {!isStatic && <Link className="button" to="/projects">{t('back')}</Link>}
          <Button onClick={async () => { await clearCache(); setCacheCleared(true) }}>{t('clearCache')}</Button>
        </div>
        {cacheCleared && <p role="status">{t('cacheCleared')}</p>}
      </main>
    )
  }

  return (
    <main {...drop} className="local">
      <header className="local-bar">
        <h1 title={file.name}>{file.name}</h1>
        <span role="status" className="hint">
          {status === 'loading' ? `${t('loading')} ${Math.round(progress * 100)}%` : status === 'loaded' && t(fromCache ? 'loadedFromCache' : 'loaded')}
        </span>
        <div className="actions">
          {status === 'loading' && <Button onClick={close}>{t('cancel')}</Button>}
          <Button onClick={choose}>{t('openAnother')}</Button>
          <LanguageButton />
          {fileInput}
        </div>
      </header>
      <Alert text={problem} />

      <div className="local-panes">
        <section aria-labelledby="local-tree">
          <h2 id="local-tree">{t('tree')}</h2>
          {tree.length > 0 && (
            <ModelTree
              nodes={tree} selectedKey={path.at(-1) ?? null} reveal={path}
              onSelect={handleTreeSelect} onZoom={node => viewerRef.current?.fit(node.ids)}
            />
          )}
        </section>

        <section className="view-3d" aria-label={t('view3d')}>
          <IfcViewer
            ref={viewerRef}
            localFile={file}
            onItemPicked={handleItemPicked}
            onProgress={setProgress}
            onLoaded={handleLoaded}
            onError={handleError}
          />
          {status === 'loaded' && <ViewerToolbar showFloorPlans {...toolbar} />}
        </section>

        <section aria-labelledby="local-properties">
          <h2 id="local-properties">{t('properties')}</h2>
          {selection.count > 1
            ? <p className="empty">{selection.count} {t('selectedCount')}</p>
            : <PropertiesPanel element={selection.element && details} emptyText={t('pickHint')} />}
        </section>
      </div>
    </main>
  )
}
