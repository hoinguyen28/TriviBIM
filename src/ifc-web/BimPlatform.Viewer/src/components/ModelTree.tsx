import { useEffect, useMemo, useRef, useState } from 'react'
import { filterTree, type TreeNode } from '../viewer/engine/modelData'
import { useI18n } from '../i18n'

type Props = {
  nodes: TreeNode[]
  selectedKey: string | null
  /** Branches to open so that an element picked in 3D becomes visible. */
  reveal: string[]
  onSelect: (node: TreeNode) => void
  onZoom: (node: TreeNode) => void
}

const PAGE = 200

export default function ModelTree({ nodes, selectedKey, reveal, onSelect, onZoom }: Props) {
  const { t } = useI18n()
  const [query, setQuery] = useState('')
  const [toggled, setToggled] = useState<Record<string, boolean>>({})
  const [revealed, setRevealed] = useState(reveal)
  const shown = useMemo(() => filterTree(nodes, query), [nodes, query])

  if (revealed !== reveal) {
    setRevealed(reveal)
    setToggled((state) => ({ ...state, ...Object.fromEntries(reveal.slice(0, -1).map((key) => [key, true])) }))
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', minHeight: 0, flex: 1 }}>
      <input
        value={query}
        onChange={(e) => setQuery(e.target.value)}
        placeholder={t('search')}
        aria-label={t('search')}
        style={{ margin: 8, padding: '5px 8px', fontSize: 12, borderRadius: 4, border: '1px solid #4b5563', background: '#374151', color: '#e5e5e5' }}
      />
      <div role="tree" aria-label={t('tree')} style={{ overflow: 'auto', flex: 1, paddingBottom: 8 }}>
        {shown.length === 0 && <div style={{ padding: 12, fontSize: 12, color: '#9ca3af' }}>{t('noResults')}</div>}
        <Level
          nodes={shown} depth={0} toggled={toggled} searching={query.trim() !== ''} selectedKey={selectedKey}
          onToggle={(key, open) => setToggled((state) => ({ ...state, [key]: open }))}
          onSelect={onSelect} onZoom={onZoom}
        />
      </div>
    </div>
  )
}

type LevelProps = {
  nodes: TreeNode[]
  depth: number
  toggled: Record<string, boolean>
  searching: boolean
  selectedKey: string | null
  onToggle: (key: string, open: boolean) => void
  onSelect: (node: TreeNode) => void
  onZoom: (node: TreeNode) => void
}

function Level({ nodes, ...props }: LevelProps) {
  const [limit, setLimit] = useState(PAGE)
  const selectedIndex = nodes.findIndex((node) => node.key === props.selectedKey)
  const count = Math.max(limit, selectedIndex + 1)
  return (
    <>
      {nodes.slice(0, count).map((node) => <Row key={node.key} node={node} {...props} />)}
      {nodes.length > count && (
        <button
          onClick={() => setLimit(count + PAGE)}
          style={{ marginLeft: 12 + props.depth * 14, background: 'none', border: 'none', color: '#60a5fa', fontSize: 12, cursor: 'pointer', padding: '4px 0' }}
        >
          + {nodes.length - count}
        </button>
      )}
    </>
  )
}

function Row({ node, ...props }: Omit<LevelProps, 'nodes'> & { node: TreeNode }) {
  const { depth, toggled, searching, selectedKey, onToggle, onSelect, onZoom } = props
  const ref = useRef<HTMLDivElement>(null)
  const selected = node.key === selectedKey
  const hasChildren = node.children.length > 0
  // The project, site and building levels start open; storeys stay closed to keep the list short.
  const open = toggled[node.key] ?? (searching ? node.ids.length <= PAGE : /^IFC(PROJECT|SITE|BUILDING)$/.test(node.category))

  useEffect(() => {
    if (selected) ref.current?.scrollIntoView({ block: 'nearest' })
  }, [selected])

  return (
    <>
      <div
        ref={ref}
        role="treeitem"
        aria-expanded={hasChildren ? open : undefined}
        aria-selected={selected}
        tabIndex={0}
        title={node.label}
        onClick={() => onSelect(node)}
        onDoubleClick={() => onZoom(node)}
        onKeyDown={(e) => {
          if (e.key === 'Enter') onSelect(node)
          else if (e.key === 'ArrowRight' && hasChildren) onToggle(node.key, true)
          else if (e.key === 'ArrowLeft' && hasChildren) onToggle(node.key, false)
        }}
        style={{
          display: 'flex', alignItems: 'center', gap: 4, padding: '3px 8px', paddingLeft: 4 + depth * 14,
          fontSize: 12, cursor: 'pointer', whiteSpace: 'nowrap', background: selected ? '#1d4ed8' : 'transparent',
        }}
      >
        <span
          aria-hidden
          onClick={(e) => { e.stopPropagation(); if (hasChildren) onToggle(node.key, !open) }}
          onDoubleClick={(e) => e.stopPropagation()}
          style={{ width: 16, textAlign: 'center', color: '#9ca3af', flexShrink: 0 }}
        >
          {hasChildren ? (open ? '▾' : '▸') : ''}
        </span>
        <span style={{ overflow: 'hidden', textOverflow: 'ellipsis' }}>{node.label}</span>
        {hasChildren && node.localId === null && <span style={{ color: '#9ca3af' }}>({node.children.length})</span>}
      </div>
      {hasChildren && open && <Level {...props} nodes={node.children} depth={depth + 1} />}
    </>
  )
}
