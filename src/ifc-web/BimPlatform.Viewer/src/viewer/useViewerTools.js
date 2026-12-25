import { useCallback, useMemo, useState } from 'react'

const INITIAL = {
  clipperActive: false, dimensionsActive: false, shadowActive: false, isolateActive: false,
  planKeys: [], planLabels: {}, planComputing: false, currentPlan: null,
}

/** Toolbar state and handlers shared by the local and the server viewer pages. */
export function useViewerTools(viewerRef, modelID) {
  const [state, setState] = useState(INITIAL)
  const patch = useCallback((change) => setState(s => ({ ...s, ...change })), [])
  const reset = useCallback(() => setState(INITIAL), [])

  const handlers = useMemo(() => {
    const viewer = () => viewerRef.current
    return {
      onToggleClipper: () => {
        viewer()?.setClipperActive(!state.clipperActive)
        viewer()?.setDimensionsActive(false)
        patch({ clipperActive: !state.clipperActive, dimensionsActive: false })
      },
      onDeleteAllPlanes: () => viewer()?.deleteAllPlanes(),
      onToggleDimensions: () => {
        viewer()?.setDimensionsActive(!state.dimensionsActive)
        patch({ dimensionsActive: !state.dimensionsActive })
      },
      onDeleteAllDimensions: () => viewer()?.deleteAllDimensions(),
      onHideSelected: () => viewer()?.hideSelected(),
      onShowAll: () => { viewer()?.showAll(); patch({ isolateActive: false }) },
      onIsolate: async () => { if (await viewer()?.isolateSelected()) patch({ isolateActive: true }) },
      onExitIsolate: () => { viewer()?.exitIsolate(); patch({ isolateActive: false }) },
      onToggleShadow: async () => {
        if (state.shadowActive) viewer()?.deleteShadow(modelID)
        else await viewer()?.renderShadow(modelID)
        patch({ shadowActive: !state.shadowActive })
      },
      onComputePlans: async () => {
        patch({ planComputing: true })
        try {
          const { keys, labels } = await viewer().computePlans(modelID)
          patch({ planKeys: keys, planLabels: labels })
        } finally {
          patch({ planComputing: false })
        }
      },
      onGoToPlan: async (key) => {
        if (!key) return
        patch({ currentPlan: key })
        await viewer()?.goToPlan(modelID, key)
      },
      onExitPlanView: async () => {
        patch({ currentPlan: null })
        await viewer()?.exitPlanView()
      },
    }
  }, [viewerRef, modelID, state, patch])

  return { toolbar: { ...state, inPlanView: state.currentPlan !== null, ...handlers }, reset }
}
