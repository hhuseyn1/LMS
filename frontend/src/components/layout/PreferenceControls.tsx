import { Monitor, Moon, Sun, type LucideIcon } from 'lucide-react'
import { LANGUAGES, language, setLanguage, t } from '@/i18n'
import { cn } from '@/lib/cn'
import { setThemePreference, useThemePreference, type ThemePreference } from '@/lib/theme'

const THEMES: { value: ThemePreference; icon: LucideIcon; label: () => string }[] = [
  { value: 'light', icon: Sun, label: () => t('Light theme') },
  { value: 'dark', icon: Moon, label: () => t('Dark theme') },
  { value: 'system', icon: Monitor, label: () => t('Match system theme') },
]

const group = 'inline-flex rounded-md bg-sunken p-0.5'
const item = 'flex h-9 items-center justify-center rounded-[5px] text-[13px] font-medium transition-colors sm:h-7'
const on = 'bg-surface text-ink shadow-[0_0_0_1px_var(--color-line)]'
const off = 'text-ink-3 hover:text-ink'

/** Language and theme switchers. Language reloads the page; theme applies instantly. */
export function PreferenceControls({ className }: { className?: string }) {
  const theme = useThemePreference()

  return (
    <div className={cn('flex items-center justify-between gap-2', className)}>
      <div role="radiogroup" aria-label={t('Language')} className={group}>
        {LANGUAGES.map((option) => (
          <button
            key={option.code}
            type="button"
            role="radio"
            aria-checked={option.code === language}
            title={option.name}
            lang={option.code}
            onClick={() => option.code !== language && setLanguage(option.code)}
            className={cn(item, 'w-10 sm:w-9', option.code === language ? on : off)}
          >
            {option.label}
          </button>
        ))}
      </div>
      <div role="radiogroup" aria-label={t('Theme')} className={group}>
        {THEMES.map(({ value, icon: Icon, label }) => (
          <button
            key={value}
            type="button"
            role="radio"
            aria-checked={theme === value}
            aria-label={label()}
            title={label()}
            onClick={() => setThemePreference(value)}
            className={cn(item, 'w-10 sm:w-8', theme === value ? on : off)}
          >
            <Icon className="size-4" aria-hidden="true" />
          </button>
        ))}
      </div>
    </div>
  )
}
