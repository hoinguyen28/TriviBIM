import { useCallback, useEffect, useRef, useState } from 'react'
import { useI18n, type TextKey } from '../../i18n'
import { download } from '../../shared/api/download'
import { useLoad } from '../../shared/hooks/useLoad'
import { Alert } from '../../shared/ui/Alert'
import { Button } from '../../shared/ui/Button'
import { ProgressBar } from '../../shared/ui/ProgressBar'
import IfcViewer from '../../viewer/IfcViewer'
import type { ViewerHandle } from '../../viewer/viewerHandle'
import { useViewerTools } from '../../viewer/useViewerTools'
import ViewerToolbar from '../../viewer/ViewerToolbar'
import { versionPath } from '../versions/versionsApi'
import type { VersionRef } from './elementsApi'
import type { Selection } from './selection'

type Props = { version: VersionRef; selection: Selection | null; onSelect: (selection: Selection | null) => void }

/** The model of one version in 3D. Loaded separately, because the engine is large. */
export default function ViewerPane({ version, selection, onSelect }: Props) {
  const { t } = useI18n()
  const viewer = useRef<ViewerHandle>(null)
  const [share, setShare] = useState(0)
  const [built, setBuilt] = useState(0)
  const [shown, setShown] = useState<'building' | 'ready' | 'failed'>('building')
  const { toolbar } = useViewerTools(viewer, 0)
  const file = useLoad(useCallback((signal: AbortSignal) => {
    setShare(0)
    return download(`${versionPath(version.projectId, version.modelId, version.versionId)}/download`, setShare, signal)
  }, [version]))

  useEffect(() => {
    if (shown === 'ready') void viewer.current?.selectByGlobalId(selection?.globalId ?? null, selection?.elementId !== undefined)
  }, [shown, selection])

  const progress = (text: TextKey, value: number) => (
    <div className="view-message">
      <ProgressBar label={t('fileProgress')} share={value} />
      <p>{t(text, { percent: Math.floor(value * 100) })}</p>
    </div>
  )

  if (!file.data) {
    if (file.loading) return progress('fileDownloading', share)
    return <div className="view-message"><Alert text="fileNotDownloaded"><Button onClick={file.reload}>{t('tryAgain')}</Button></Alert></div>
  }
  return (
    <>
      <IfcViewer
        ref={viewer} localFile={file.data}
        onProgress={setBuilt} onLoaded={() => setShown('ready')} onError={() => setShown('failed')}
        onElementPicked={(globalId) => onSelect(globalId ? { globalId } : null)}
      />
      {shown === 'building' && progress('fileOpening', built)}
      {shown === 'failed' && <div className="view-message"><Alert text="fileNotShown" /></div>}
      {shown === 'ready' && <ViewerToolbar showFloorPlans {...toolbar} />}
    </>
  )
}
