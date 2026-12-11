<script lang="ts">
  import { Link, page } from '@inertiajs/svelte'
  import type { Snippet } from 'svelte'
  import type { SharedProps } from '../types'

  let { children }: { children: Snippet } = $props()
  const app = $derived((page.props as unknown as SharedProps).app)
  const success = $derived(page.flash?.success as string | undefined)
</script>

<div class="shell">
  <header>
    <strong>{app.name} · {app.frontend}</strong>
    <nav>
      <Link href="/" class={page.url === '/' ? 'active' : ''}>Home</Link>
      <Link href="/todos" class={page.url.startsWith('/todos') ? 'active' : ''}>Todos</Link>
    </nav>
  </header>
  {#if success}
    <p class="flash" role="status">{success}</p>
  {/if}
  <main>{@render children()}</main>
</div>
