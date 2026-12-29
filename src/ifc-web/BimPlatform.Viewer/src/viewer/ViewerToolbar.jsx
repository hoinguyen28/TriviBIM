import { useI18n } from '../i18n'

export default function ViewerToolbar({
  showFloorPlans = false,
  clipperActive = false,
  dimensionsActive = false,
  shadowActive = false,
  isolateActive = false,
  inPlanView = false,
  planKeys = [],
  planLabels = {},
  planComputing = false,
  currentPlan = null,
  onToggleClipper,
  onDeleteAllPlanes,
  onToggleDimensions,
  onDeleteAllDimensions,
  onHideSelected,
  onShowAll,
  onIsolate,
  onExitIsolate,
  onToggleShadow,
  onComputePlans,
  onGoToPlan,
  onExitPlanView,
}) {
  const { t } = useI18n()

  const divider = (
    <div style={{ height: 1, background: '#4b5563', margin: '4px 0' }} />
  )

  const btn = (icon, active, onClick, title, disabled = false) => (
    <button
      key={title}
      title={title}
      aria-label={title}
      onClick={onClick}
      disabled={disabled}
      style={{
        display: 'block',
        width: 36,
        height: 36,
        border: 'none',
        borderRadius: 4,
        cursor: disabled ? 'default' : 'pointer',
        fontSize: 16,
        lineHeight: '36px',
        padding: 0,
        textAlign: 'center',
        background: active ? '#1d4ed8' : disabled ? '#1f2937' : '#374151',
        color: disabled ? '#4b5563' : '#e5e5e5',
        marginBottom: 4,
        flexShrink: 0,
      }}
    >
      {icon}
    </button>
  )

  return (
    <div
      style={{
        position: 'absolute',
        top: 8,
        left: 8,
        zIndex: 10,
        display: 'flex',
        flexDirection: 'column',
        background: 'rgba(17, 24, 39, 0.88)',
        borderRadius: 6,
        padding: 6,
        userSelect: 'none',
      }}
    >
      {/* Group 1: Section Cuts */}
      {btn('✂', clipperActive, onToggleClipper, t(clipperActive ? 'sectionOff' : 'sectionOn'))}
      {clipperActive && btn('🗑', false, onDeleteAllPlanes, t('sectionClear'))}

      {divider}

      {/* Group 2: Dimensions */}
      {btn('📏', dimensionsActive, onToggleDimensions, t(dimensionsActive ? 'measureOff' : 'measureOn'))}
      {dimensionsActive && btn('🗑', false, onDeleteAllDimensions, t('measureClear'))}

      {divider}

      {/* Group 3: Hide / Show / Isolate */}
      {btn('👁', false, onHideSelected, t('hide'))}
      {btn('👁‍🗨', false, onShowAll, t('showAll'))}
      {!isolateActive
        ? btn('🔍', false, onIsolate, t('isolate'))
        : btn('↩', true, onExitIsolate, t('isolateExit'))
      }

      {divider}

      {/* Group 4: Shadow */}
      {btn('🌑', shadowActive, onToggleShadow, t(shadowActive ? 'shadowOff' : 'shadowOn'))}

      {/* Group 5: Floor Plans */}
      {showFloorPlans && (
        <>
          {divider}
          {planKeys.length === 0 ? (
            btn('🏢', false, onComputePlans, t(planComputing ? 'plansComputing' : 'plansCompute'), planComputing)
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
              <select
                aria-label={t('plansPick')}
                value={currentPlan ?? ''}
                onChange={e => onGoToPlan(e.target.value)}
                style={{
                  background: '#374151',
                  color: '#e5e5e5',
                  border: '1px solid #4b5563',
                  borderRadius: 4,
                  fontSize: 11,
                  padding: '3px 4px',
                  cursor: 'pointer',
                  width: 130,
                  outline: 'none',
                }}
              >
                <option value="">{t('plansPick')}</option>
                {planKeys.map(k => (
                  <option key={k} value={k}>{planLabels[k] ?? k}</option>
                ))}
              </select>
              {inPlanView && btn('↩', true, onExitPlanView, t('plansExit'))}
            </div>
          )}
        </>
      )}
    </div>
  )
}
