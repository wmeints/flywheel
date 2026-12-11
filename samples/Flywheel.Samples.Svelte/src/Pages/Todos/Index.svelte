<script lang="ts">
  import { router, useForm } from '@inertiajs/svelte'
  import Layout from '../../Layouts/Layout.svelte'
  import type { Todo } from '../../types'

  let { todos }: { todos: Todo[] } = $props()

  const form = useForm({ title: '' })

  function submit(event: SubmitEvent) {
    event.preventDefault()
    form.post('/todos', { preserveScroll: true, onSuccess: () => form.reset() })
  }
</script>

<Layout>
  <h1>Todos</h1>
  <form class="card" onsubmit={submit}>
    <label for="title">New todo</label>
    <input id="title" bind:value={form.title} />
    <button type="submit" disabled={form.processing}>Add</button>
    {#if form.errors.title}
      <p class="error">{form.errors.title}</p>
    {/if}
  </form>
  <ul class="todos">
    {#each todos as todo (todo.id)}
      <li class:done={todo.done}>
        <label>
          <input
            type="checkbox"
            checked={todo.done}
            onchange={() => router.put(`/todos/${todo.id}/toggle`, {}, { preserveScroll: true })}
          />
          {todo.title}
        </label>
        <button class="link" onclick={() => router.delete(`/todos/${todo.id}`, { preserveScroll: true })}>Delete</button>
      </li>
    {/each}
  </ul>
</Layout>
