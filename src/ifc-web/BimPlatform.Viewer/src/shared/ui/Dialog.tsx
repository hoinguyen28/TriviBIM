import { useId, useLayoutEffect, useRef, type ReactNode } from 'react'

type Props = {
  title: string
  role?: 'dialog' | 'alertdialog'
  /** Escape was pressed. */
  onClose: () => void
  children: ReactNode
}

/** The browser keeps the focus inside, and gives it back when the dialog closes. */
export function Dialog({ title, role = 'dialog', onClose, children }: Props) {
  const ref = useRef<HTMLDialogElement>(null)
  const id = useId()

  useLayoutEffect(() => {
    const dialog = ref.current!
    dialog.showModal()
    // Closed before it leaves the page: only then does the focus go back.
    return () => dialog.close()
  }, [])

  return (
    <dialog
      ref={ref}
      role={role}
      aria-labelledby={id}
      onCancel={(event) => {
        if (event.target !== event.currentTarget) return
        event.preventDefault()
        onClose()
      }}
      // Browsers let a second Escape close a dialog without asking first, also one that has to stay.
      onClose={(event) => {
        const dialog = event.currentTarget
        if (event.target !== dialog || dialog.open) return
        onClose()
        setTimeout(() => { if (dialog.isConnected && !dialog.open) dialog.showModal() })
      }}
    >
      <h2 id={id}>{title}</h2>
      {children}
    </dialog>
  )
}
