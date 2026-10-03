import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { SearchInput } from './SearchInput'
import { Select } from './controls'
import { t } from '@/i18n'

interface SearchSelectProps<T> {
  value: string
  onChange: (id: string) => void
  /** Stable cache key for this kind of lookup. */
  queryKey: string
  /** Fetches matches for the typed term (empty term → first results). */
  search: (term: string) => Promise<T[]>
  getId: (item: T) => string
  getLabel: (item: T) => string
  isOptionDisabled?: (item: T) => boolean
  searchLabel: string
  placeholder: string
  disabled?: boolean
  /** Keep the already-chosen item visible even if it isn't in the current results. */
  selected?: { id: string; label: string } | null
}

/**
 * Pick one item from a server-searched list: a search box plus a native select
 * of the matches. Works with long lists without loading everything.
 */
export function SearchSelect<T>({
  value,
  onChange,
  queryKey,
  search,
  getId,
  getLabel,
  isOptionDisabled,
  searchLabel,
  placeholder,
  disabled,
  selected,
}: SearchSelectProps<T>) {
  const [term, setTerm] = useState('')
  const debounced = useDebouncedValue(term.trim(), 300)
  const results = useQuery({
    queryKey: ['search-select', queryKey, debounced],
    queryFn: () => search(debounced),
    staleTime: 60_000,
  })

  const items = results.data ?? []
  const hasSelected = items.some((item) => getId(item) === value)

  return (
    <div className="space-y-2">
      <SearchInput value={term} onChange={setTerm} label={searchLabel} placeholder={t('Search {{value}}', { value: searchLabel.toLowerCase() })} />
      <Select
        value={value}
        disabled={disabled}
        onChange={(event) => onChange(event.target.value)}
        aria-busy={results.isFetching}
      >
        <option value="">{results.isPending ? t('Loading…') : results.isError ? t('Could not load options') : placeholder}</option>
        {selected && !hasSelected && value === selected.id && <option value={selected.id}>{selected.label}</option>}
        {items.map((item) => (
          <option key={getId(item)} value={getId(item)} disabled={isOptionDisabled?.(item)}>
            {getLabel(item)}
          </option>
        ))}
      </Select>
      {results.isSuccess && items.length === 0 && <p className="text-xs text-ink-3">{t('No matches.')}</p>}
    </div>
  )
}
