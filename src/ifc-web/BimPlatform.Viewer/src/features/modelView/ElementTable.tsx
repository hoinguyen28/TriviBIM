import { useI18n } from '../../i18n'
import type { ElementItem } from './elementsApi'

type Props = { items: ElementItem[]; selectedId?: string; onSelect: (item: ElementItem) => void }

export function ElementTable({ items, selectedId, onSelect }: Props) {
  const { t } = useI18n()
  return (
    <table className="elements">
      <thead>
        <tr>
          <th scope="col">{t('columnName')}</th>
          <th scope="col">{t('columnType')}</th>
          <th scope="col">{t('filterStorey')}</th>
          <th scope="col">{t('filterTag')}</th>
        </tr>
      </thead>
      <tbody>
        {items.map((item) => (
          <tr key={item.id} aria-current={item.globalId === selectedId || undefined} onClick={() => onSelect(item)}>
            <td>
              <button type="button" className="link">{item.name || item.longName || item.globalId}</button>
              {item.name && item.longName && item.longName !== item.name && <span className="hint"> {item.longName}</span>}
            </td>
            <td>{item.ifcType}</td>
            <td>{item.storeyName}</td>
            <td>{item.tag}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
