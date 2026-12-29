import { useId, useLayoutEffect, useRef } from 'react'
import { FormBody, type FormFrameProps } from './FormBody'

/** For adding something: a part of the page, so that the page and its menu stay usable. */
export function FormPanel({ title, onClose, ...body }: FormFrameProps) {
  const close = () => { if (!body.form.busy || body.canStop) onClose() }
  const ref = useRef<HTMLElement>(null)
  const id = useId()

  useLayoutEffect(() => {
    const opener = document.activeElement
    ref.current!.querySelector<HTMLElement>('input, select, textarea')?.focus()
    return () => { if (opener instanceof HTMLElement) opener.focus() }
  }, [])

  return (
    <section
      ref={ref} className="panel" aria-labelledby={id}
      onKeyDown={(event) => { if (event.key === 'Escape') close() }}
    >
      <h2 id={id}>{title}</h2>
      <FormBody {...body} onClose={close} />
    </section>
  )
}
