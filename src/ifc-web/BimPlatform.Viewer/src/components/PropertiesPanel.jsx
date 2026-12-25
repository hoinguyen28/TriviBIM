export default function PropertiesPanel({ element, emptyText = 'Click an element to see its properties.' }) {
  if (!element) {
    return (
      <div style={{ padding: 16, color: '#6b7280', fontSize: 13 }}>
        {emptyText}
      </div>
    )
  }

  return (
    <div style={{ padding: 12, overflowY: 'auto', flex: 1 }}>
      <div style={{ marginBottom: 12 }}>
        <div style={{ fontWeight: 700, fontSize: 14 }}>{element.name}</div>
        <div style={{ fontSize: 12, color: '#9ca3af' }}>{element.ifcType}{element.storeyName ? ` · ${element.storeyName}` : ''}</div>
      </div>

      {element.propertySets?.map((group, i) => (
        <details key={`${group.setName}-${i}`} open style={{ marginBottom: 8 }}>
          <summary style={{
            cursor: 'pointer', fontWeight: 600, fontSize: 12,
            padding: '4px 0', borderBottom: '1px solid #374151'
          }}>
            {group.setName}
          </summary>
          <table style={{ width: '100%', borderCollapse: 'collapse', marginTop: 4 }}>
            <tbody>
              {group.properties.map((p, j) => (
                <tr key={`${p.name}-${j}`} style={{ borderBottom: '1px solid #1f2937' }}>
                  <td style={{ padding: '3px 4px', fontSize: 11, color: '#9ca3af', width: '40%' }}>{p.name}</td>
                  <td style={{ padding: '3px 4px', fontSize: 11, overflowWrap: 'anywhere' }}>{p.value ?? '—'}</td>
                  <td style={{ padding: '3px 4px', fontSize: 11, color: '#6b7280' }}>{p.unit ?? ''}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </details>
      ))}
    </div>
  )
}
