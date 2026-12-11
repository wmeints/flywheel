import { Deferred, router } from '@inertiajs/react'
import Layout from '../Layouts/Layout'
import type { TodoStats } from '../types'

type Props = { serverTime: string; stats?: TodoStats }

export default function Home({ serverTime, stats }: Props) {
  return (
    <Layout>
      <h1>ASP.NET Core MVC + React</h1>
      <p>
        Server time: <time data-testid="server-time">{serverTime}</time>{' '}
        <button onClick={() => router.reload({ only: ['serverTime'] })}>Refresh (partial reload)</button>
      </p>
      <section className="card">
        <h2>Stats (deferred prop)</h2>
        <Deferred data="stats" fallback={<p>Loading stats…</p>}>
          <p data-testid="stats">
            {stats?.done} of {stats?.total} todos done
          </p>
        </Deferred>
      </section>
    </Layout>
  )
}
