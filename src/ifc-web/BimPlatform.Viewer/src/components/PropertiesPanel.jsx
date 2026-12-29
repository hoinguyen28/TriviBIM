export default function PropertiesPanel({ element, emptyText = null }) {
  if (!element) return <p className="empty">{emptyText}</p>

  return (
    <div className="properties">
      <div>
        <div className="row-name">{element.name}</div>
        <div className="hint">{element.ifcType}{element.storeyName ? ` · ${element.storeyName}` : ''}</div>
      </div>

      {element.propertySets?.map((group, i) => (
        <details key={`${group.setName}-${i}`} open>
          <summary>{group.setName}</summary>
          <table>
            <tbody>
              {group.properties.map((p, j) => (
                <tr key={`${p.name}-${j}`}>
                  <th scope="row">{p.name}</th>
                  <td>{p.value ?? '—'}{p.unit ? ` ${p.unit}` : ''}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </details>
      ))}
    </div>
  )
}
