import { lazy, type ComponentType, type ReactElement } from 'react'

/** Element for a route component that is loaded on demand (code-split per page). */
export function page(loader: () => Promise<{ default: ComponentType }>): ReactElement {
  const Page = lazy(loader)
  return <Page />
}
