<script lang="ts">
  import { Deferred, router } from '@inertiajs/svelte'
  import Layout from '../Layouts/Layout.svelte'
  import type { TodoStats } from '../types'

  let { serverTime, stats }: { serverTime: string; stats?: TodoStats } = $props()
</script>

<Layout>
  <h1>ASP.NET Core minimal APIs + Svelte</h1>
  <p>
    Server time: <time data-testid="server-time">{serverTime}</time>
    <button onclick={() => router.reload({ only: ['serverTime'] })}>Refresh (partial reload)</button>
  </p>
  <section class="card">
    <h2>Stats (deferred prop)</h2>
    <Deferred data="stats">
      {#snippet fallback()}<p>Loading stats…</p>{/snippet}
      <p data-testid="stats">{stats?.done} of {stats?.total} todos done</p>
    </Deferred>
  </section>
</Layout>
