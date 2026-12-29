import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { useI18n } from '../../i18n'
import { usePageTitle } from '../hooks/usePageTitle'

export type Crumb = { to: string; text: string }

type Props = { title: string; crumbs?: Crumb[]; note?: ReactNode; children?: ReactNode }

/** The heading of a page, the way back to the pages above it, and its main actions. */
export function PageHeader({ title, crumbs = [], note, children }: Props) {
  const { t } = useI18n()
  usePageTitle(title)
  return (
    <header className="page-header">
      {crumbs.length > 0 && (
        <nav aria-label={t('breadcrumb')} className="crumbs">
          {crumbs.map(({ to, text }) => <Link key={to} to={to}>{text}</Link>)}
        </nav>
      )}
      <div className="page-title">
        <div>
          <h1>{title}</h1>
          {note}
        </div>
        {children && <div className="actions">{children}</div>}
      </div>
    </header>
  )
}
