import { useI18n } from '../../i18n'
import { SelectField } from '../../shared/ui/SelectField'
import { TextField } from '../../shared/ui/TextField'
import { ELEMENT_TYPES, type ElementQuery } from './elementsApi'

type Props = { query: ElementQuery; onChange: (change: Partial<ElementQuery>) => void }

export function ElementFilters({ query, onChange }: Props) {
  const { t } = useI18n()
  return (
    <div className="filters">
      <TextField label="filterSearch" value={query.search} onChange={(search) => onChange({ search })} />
      <SelectField<ElementQuery['type']>
        label="filterType" value={query.type} onChange={(type) => onChange({ type })}
        options={[{ value: '', text: t('allTypes') }, ...ELEMENT_TYPES.map((type) => ({ value: type, text: t(`type${type}`) }))]}
      />
      <TextField label="filterStorey" value={query.storey} onChange={(storey) => onChange({ storey })} />
      <TextField label="filterTag" value={query.tag} onChange={(tag) => onChange({ tag })} />
    </div>
  )
}
