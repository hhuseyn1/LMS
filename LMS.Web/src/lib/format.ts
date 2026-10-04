import { API_BASE_URL } from './config'

export function fullName(person: { name?: string | null; surname?: string | null; patronymic?: string | null } | null | undefined): string {
  if (!person) return ''
  return [person.name, person.surname, person.patronymic].filter((part) => part && part.trim()).join(' ')
}

export function shortName(person: { name?: string | null; surname?: string | null } | null | undefined): string {
  if (!person) return ''
  return [person.name, person.surname].filter((part) => part && part.trim()).join(' ')
}

export function initials(label: string | null | undefined): string {
  if (!label) return '?'
  const parts = label.trim().split(/\s+/).filter(Boolean)
  if (parts.length === 0) return '?'
  if (parts.length === 1) return parts[0][0].toUpperCase()
  return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase()
}

export function formatMoney(amount: number | null | undefined): string {
  if (amount === null || amount === undefined) return '—'
  return `${amount.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} AZN`
}

export function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

export function mediaUrl(path: string | null | undefined): string | undefined {
  if (!path) return undefined
  if (/^https?:\/\//i.test(path)) return path
  return `${API_BASE_URL}${path.startsWith('/') ? '' : '/'}${path}`
}

export function percent(part: number, total: number): number {
  return total > 0 ? Math.round((part / total) * 100) : 0
}

/** Suggests a login for staff/students the same way the old admin did. */
export function suggestEmail(name?: string, surname?: string, patronymic?: string): string {
  const clean = (value?: string) =>
    (value ?? '')
      .toLowerCase()
      .trim()
      .replace(/ə/g, 'e')
      .replace(/ü/g, 'u')
      .replace(/ö/g, 'o')
      .replace(/ğ/g, 'g')
      .replace(/ı/g, 'i')
      .replace(/ş/g, 's')
      .replace(/ç/g, 'c')
      .replace(/\s+/g, '')
  const parts = [clean(name), clean(surname), clean(patronymic)].filter(Boolean)
  return parts.length ? `${parts.join('.')}@lms.edu` : ''
}

export function generatePassword(length = 14): string {
  const lower = 'abcdefghijkmnpqrstuvwxyz'
  const upper = 'ABCDEFGHJKLMNPQRSTUVWXYZ'
  const digits = '23456789'
  const special = '!@#$%'
  const all = lower + upper + digits + special
  const pick = (set: string) => set[crypto.getRandomValues(new Uint32Array(1))[0] % set.length]
  const chars = [pick(upper), pick(digits), pick(special)]
  while (chars.length < length) chars.push(pick(all))
  for (let i = chars.length - 1; i > 0; i--) {
    const j = crypto.getRandomValues(new Uint32Array(1))[0] % (i + 1)
    ;[chars[i], chars[j]] = [chars[j], chars[i]]
  }
  return chars.join('')
}
