import { useEffect, useRef, forwardRef, useImperativeHandle } from 'react'
import { ViewerEngine } from './engine/ViewerEngine'
import { loadIfcBlob } from './engine/loadModel'

// Callers pass this back to the plan and shadow methods; one model is open at a time.
const MODEL_ID = 0

/** @type {import('react').ForwardRefExoticComponent<import('./viewerHandle').ViewerProps & import('react').RefAttributes<import('./viewerHandle').ViewerHandle>>} */
const IfcViewer = forwardRef(function IfcViewer(
  { localFile, onElementPicked, onItemPicked, onLoaded, onProgress, onError },
  ref
) {
  const containerRef = useRef(null)
  const engineRef = useRef(null)
  const callbacks = useRef({})

  useEffect(() => {
    callbacks.current = { onElementPicked, onItemPicked, onLoaded, onProgress, onError }
  })

  useImperativeHandle(ref, () => ({
    viewer: () => engineRef.current,

    setClipperActive: (active) => engineRef.current?.setClipping(active),
    deleteAllPlanes: () => engineRef.current?.deletePlanes(),

    setDimensionsActive: (active) => engineRef.current?.setMeasuring(active),
    deleteAllDimensions: () => engineRef.current?.deleteMeasurements(),

    selectByGlobalId: (globalId, zoom) => engineRef.current?.selectByGlobalId(globalId, zoom),
    select: (ids) => engineRef.current?.select(ids),
    fit: (ids) => engineRef.current?.fit(ids),
    hideSelected: () => engineRef.current?.hideSelected(),
    showAll: () => engineRef.current?.showAll(),
    isolateSelected: () => engineRef.current?.isolateSelected(),
    exitIsolate: () => engineRef.current?.exitIsolate(),

    computePlans: async () => {
      const plans = await engineRef.current?.computePlans() ?? []
      return { keys: plans.map(p => p.key), labels: Object.fromEntries(plans.map(p => [p.key, p.name])) }
    },
    goToPlan: (_modelID, key) => engineRef.current?.openPlan(key),
    exitPlanView: () => engineRef.current?.closePlan(),

    renderShadow: async () => engineRef.current?.setShadow(true),
    deleteShadow: () => engineRef.current?.setShadow(false),

    getTree: () => engineRef.current?.getTree(),
    getDetails: (id, storeyName, labels) => engineRef.current?.getDetails(id, storeyName, labels),
  }), [])

  useEffect(() => {
    const abort = new AbortController()
    let latestPick = 0
    const engine = new ViewerEngine(containerRef.current, {
      onPick: async (localId) => {
        callbacks.current.onItemPicked?.(localId)
        if (!callbacks.current.onElementPicked) return
        const pick = ++latestPick
        const globalId = localId === null ? null : await engine.getGuid(localId)
        if (pick === latestPick && !abort.signal.aborted) callbacks.current.onElementPicked(globalId)
      },
    })
    engineRef.current = engine

    const load = async () => {
      if (!localFile) return
      try {
        const { data, fromCache } = await loadIfcBlob(localFile, v => callbacks.current.onProgress?.(v), abort.signal)
        await engine.load(data)
        if (!abort.signal.aborted) callbacks.current.onLoaded?.(MODEL_ID, { fromCache })
      } catch (err) {
        if (abort.signal.aborted) return
        console.error('[IfcViewer] load error:', err)
        callbacks.current.onError?.(err)
      }
    }
    load()

    return () => {
      abort.abort(new DOMException('Viewer closed', 'AbortError'))
      engine.dispose()
      if (engineRef.current === engine) engineRef.current = null
    }
  }, [localFile])

  return (
    <div ref={containerRef} style={{ width: '100%', height: '100%', position: 'relative', overflow: 'hidden' }} />
  )
})

export default IfcViewer
