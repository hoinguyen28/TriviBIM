import type { ReactNode } from 'react'
import { useI18n, type TextKey } from '../../i18n'
import type { Loaded } from '../hooks/useLoad'
import { Alert } from './Alert'
import { Button } from './Button'
import { LoadError } from './LoadError'
import { Loading } from './Loading'
import { NotFoundPage } from './NotFoundPage'
import { PageHeader } from './PageHeader'

type Props<T> = {
  /** Heading for as long as the data, and with it the real heading, is not there. */
  title: TextKey
  page: Loaded<T>
  /** Why the last action was refused. Survives loading the page again. */
  notice?: TextKey
  wide?: boolean
  children: (data: T) => ReactNode
}

export function LoadedPage<T>({ title, page, notice, wide, children }: Props<T>) {
  const { t } = useI18n()
  const { data, error, loading, reload } = page
  if (error?.isGone) return <NotFoundPage />
  return (
    <main className={wide ? 'page wide' : 'page'}>
      {data === undefined && <PageHeader title={t(title)} />}
      <Alert text={notice} />
      {data === undefined
        ? (error && !loading ? <LoadError error={error} onRetry={reload} /> : <Loading />)
        : (
          <>
            {error && <Alert text="refreshFailed"><Button onClick={reload}>{t('tryAgain')}</Button></Alert>}
            {children(data)}
          </>
        )}
    </main>
  )
}
