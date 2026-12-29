import type { ComponentProps } from 'react'

type Props = Omit<ComponentProps<'button'>, 'disabled'> & {
  look?: 'primary' | 'danger' | 'plain'
  /** Stays focusable, so that the keyboard focus is not lost while a request is on its way. */
  inactive?: boolean
}

export function Button({ look, inactive = false, onClick, type = 'button', className = '', ...props }: Props) {
  return (
    <button
      {...props}
      type={type}
      className={`button ${look ?? ''} ${className}`}
      aria-disabled={inactive || undefined}
      onClick={(event) => {
        if (inactive) event.preventDefault()
        else onClick?.(event)
      }}
    />
  )
}
