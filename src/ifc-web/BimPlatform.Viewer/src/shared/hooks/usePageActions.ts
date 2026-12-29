import { useCallback, useState } from 'react'
import type { TextKey } from '../../i18n'
import type { Failure } from '../api/describeError'

/**
 * Which dialog of a page is open, and what happens after an action. After a refusal for a missing right the page
 * is loaded again, so that it shows only what is still allowed, and keeps the reason as `notice`.
 */
export function usePageActions<D extends { kind: string }>(reload: () => void, refreshRights: () => void) {
  const [dialog, setDialog] = useState<D | null>(null)
  const [notice, setNotice] = useState<TextKey>()

  const dismiss = useCallback(() => setNotice(undefined), [])
  const open = useCallback((next: D) => {
    setNotice(undefined)
    // A form for a new thing stays when its button is pressed again.
    setDialog((last) => (last?.kind === next.kind && Object.keys(next).length === 1 ? last : next))
  }, [])

  /** For actions of the page itself. */
  const inPage = {
    onDone: () => {
      setNotice(undefined)
      reload()
    },
    onRefused: (failure: Failure) => {
      setNotice(failure.alert)
      reload()
      refreshRights()
    },
  }
  // A late answer closes only the dialog that asked for it.
  const close = () => setDialog((last) => (last === dialog ? null : last))
  /** For what the open dialog does. */
  const inDialog = {
    onDone: () => {
      close()
      inPage.onDone()
    },
    onRefused: (failure: Failure) => {
      close()
      inPage.onRefused(failure)
    },
    onClose: close,
  }

  return { dialog, notice, open, dismiss, inPage, inDialog }
}
