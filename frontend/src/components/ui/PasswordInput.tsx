import { forwardRef, useState, type InputHTMLAttributes } from 'react'
import { Eye, EyeOff, Wand2 } from 'lucide-react'
import { cn } from '@/lib/cn'
import { generatePassword } from '@/lib/format'
import { Input } from './controls'
import { t } from '@/i18n'

interface PasswordInputProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'type'> {
  /** Shows a button that fills the field with a strong random password. */
  onGenerate?: (password: string) => void
}

export const PasswordInput = forwardRef<HTMLInputElement, PasswordInputProps>(function PasswordInput(
  { onGenerate, className, autoComplete = 'new-password', ...props },
  ref,
) {
  const [visible, setVisible] = useState(false)

  const iconButton =
    'flex size-9 items-center justify-center rounded-sm text-ink-3 hover:bg-sunken hover:text-ink sm:size-7'

  return (
    <div className="relative">
      <Input
        ref={ref}
        type={visible ? 'text' : 'password'}
        autoComplete={autoComplete}
        className={cn(onGenerate ? 'pr-[4.75rem]' : 'pr-11', className)}
        {...props}
      />
      <div className="absolute top-1/2 right-1 flex -translate-y-1/2 items-center">
        {onGenerate && (
          <button
            type="button"
            className={iconButton}
            aria-label={t('Generate a password')}
            title={t('Generate a password')}
            onClick={() => {
              onGenerate(generatePassword())
              setVisible(true)
            }}
          >
            <Wand2 className="size-4" />
          </button>
        )}
        <button
          type="button"
          className={iconButton}
          aria-label={visible ? t('Hide password') : t('Show password')}
          aria-pressed={visible}
          onClick={() => setVisible((value) => !value)}
        >
          {visible ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
        </button>
      </div>
    </div>
  )
})
