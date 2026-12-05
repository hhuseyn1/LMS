import { MONTHS_SHORT } from '@/lib/dates'
import type { MonthlyStats } from '@/types/models'
import { t } from '@/i18n'

interface Series {
  key: keyof Pick<MonthlyStats, 'newStudents' | 'newTeachers' | 'newGroups' | 'newManagers'>
  label: string
  color: string
}

const SERIES: Series[] = [
  { key: 'newStudents', label: t('Students'), color: 'var(--color-chart-1)' },
  { key: 'newTeachers', label: t('Teachers'), color: 'var(--color-chart-2)' },
  { key: 'newGroups', label: t('Groups'), color: 'var(--color-chart-3)' },
  { key: 'newManagers', label: t('Managers'), color: 'var(--color-chart-4)' },
]

const MONTHS = MONTHS_SHORT

/** Grouped bars of new people and groups per month, with a data table for assistive tech. */
export function MonthlyChart({ data }: { data: MonthlyStats[] }) {
  const months = [...data].sort((a, b) => a.year - b.year || a.month - b.month)
  const visible = SERIES.filter((series) => months.some((month) => month[series.key] > 0))
  const max = Math.max(1, ...months.flatMap((month) => visible.map((series) => month[series.key])))
  const ticks = niceTicks(max)
  const top = ticks[ticks.length - 1]

  const width = 720
  const height = 240
  const pad = { left: 32, right: 8, top: 10, bottom: 26 }
  const plotW = width - pad.left - pad.right
  const plotH = height - pad.top - pad.bottom
  const groupW = plotW / Math.max(months.length, 1)
  const barW = Math.min(18, (groupW * 0.72) / Math.max(visible.length, 1))

  return (
    <figure>
      <ul className="mb-3 flex flex-wrap gap-x-5 gap-y-1.5 text-[13px] text-ink-2">
        {visible.map((series) => (
          <li key={series.key} className="flex items-center gap-2">
            <span className="size-2.5 rounded-xs" style={{ backgroundColor: series.color }} aria-hidden="true" />
            {series.label}
          </li>
        ))}
      </ul>

      <svg viewBox={`0 0 ${width} ${height}`} className="h-auto w-full" role="img" aria-label={t('New students, teachers and groups per month')}>
        {ticks.map((tick) => {
          const y = pad.top + plotH - (tick / top) * plotH
          return (
            <g key={tick}>
              <line x1={pad.left} x2={width - pad.right} y1={y} y2={y} stroke="var(--color-line)" strokeWidth={1} />
              <text x={pad.left - 8} y={y + 4} textAnchor="end" fontSize={11} fill="var(--color-ink-3)">
                {tick}
              </text>
            </g>
          )
        })}
        {months.map((month, index) => {
          const groupX = pad.left + index * groupW + (groupW - barW * visible.length) / 2
          return (
            <g key={`${month.year}-${month.month}`}>
              {visible.map((series, i) => {
                const value = month[series.key]
                const h = (value / top) * plotH
                return (
                  <rect key={series.key} x={groupX + i * barW} y={pad.top + plotH - h} width={barW - 2} height={Math.max(h, value > 0 ? 1 : 0)} rx={2} fill={series.color}>
                    <title>{`${MONTHS[month.month - 1]} ${month.year} · ${series.label}: ${value}`}</title>
                  </rect>
                )
              })}
              <text x={pad.left + index * groupW + groupW / 2} y={height - 8} textAnchor="middle" fontSize={11} fill="var(--color-ink-3)">
                {MONTHS[month.month - 1]}
              </text>
            </g>
          )
        })}
      </svg>

      <figcaption className="sr-only">{t('Monthly counts')}</figcaption>
      <table className="sr-only">
        <caption>{t('New people and groups per month')}</caption>
        <thead>
          <tr>
            <th scope="col">{t('Month')}</th>
            {visible.map((series) => (
              <th key={series.key} scope="col">{series.label}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {months.map((month) => (
            <tr key={`${month.year}-${month.month}`}>
              <th scope="row">{MONTHS[month.month - 1]} {month.year}</th>
              {visible.map((series) => (
                <td key={series.key}>{month[series.key]}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </figure>
  )
}

function niceTicks(max: number): number[] {
  const step = max <= 5 ? 1 : max <= 10 ? 2 : max <= 25 ? 5 : max <= 50 ? 10 : Math.pow(10, Math.floor(Math.log10(max)))
  const ticks: number[] = []
  for (let tick = 0; tick < max + step; tick += step) ticks.push(tick)
  return ticks
}
