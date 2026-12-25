const STYLES = {
  Uploaded:  { background: '#3b82f6', color: '#fff' },
  Parsing:   { background: '#f59e0b', color: '#000' },
  Parsed:    { background: '#22c55e', color: '#fff' },
  Failed:    { background: '#ef4444', color: '#fff' }
}

export default function StatusBadge({ status }) {
  const style = STYLES[status] ?? { background: '#6b7280', color: '#fff' }
  return (
    <span style={{
      ...style,
      padding: '2px 10px',
      borderRadius: 12,
      fontSize: 12,
      fontWeight: 600,
      display: 'inline-block'
    }}>
      {status}
    </span>
  )
}
