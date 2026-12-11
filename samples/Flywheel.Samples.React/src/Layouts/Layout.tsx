import { Link, usePage } from '@inertiajs/react'
import type { ReactNode } from 'react'
import type { SharedProps } from '../types'

export default function Layout({ children }: { children: ReactNode }) {
  const page = usePage<SharedProps>()
  const success = page.flash?.success as string | undefined

  return (
    <div className="shell">
      <header>
        <strong>
          {page.props.app.name} · {page.props.app.frontend}
        </strong>
        <nav>
          <Link href="/" className={page.url === '/' ? 'active' : ''}>
            Home
          </Link>
          <Link href="/todos" className={page.url.startsWith('/todos') ? 'active' : ''}>
            Todos
          </Link>
        </nav>
      </header>
      {success && <p className="flash" role="status">{success}</p>}
      <main>{children}</main>
    </div>
  )
}
