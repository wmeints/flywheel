import { router, useForm } from '@inertiajs/react'
import type { FormEvent } from 'react'
import Layout from '../../Layouts/Layout'
import type { Todo } from '../../types'

export default function Index({ todos }: { todos: Todo[] }) {
  const form = useForm({ title: '' })

  function submit(event: FormEvent) {
    event.preventDefault()
    form.post('/todos', { preserveScroll: true, onSuccess: () => form.reset() })
  }

  return (
    <Layout>
      <h1>Todos</h1>
      <form onSubmit={submit} className="card">
        <label htmlFor="title">New todo</label>
        <input id="title" value={form.data.title} onChange={(e) => form.setData('title', e.target.value)} />
        <button type="submit" disabled={form.processing}>
          Add
        </button>
        {form.errors.title && <p className="error">{form.errors.title}</p>}
      </form>
      <ul className="todos">
        {todos.map((todo) => (
          <li key={todo.id} className={todo.done ? 'done' : ''}>
            <label>
              <input
                type="checkbox"
                checked={todo.done}
                onChange={() => router.put(`/todos/${todo.id}/toggle`, {}, { preserveScroll: true })}
              />
              {todo.title}
            </label>
            <button className="link" onClick={() => router.delete(`/todos/${todo.id}`, { preserveScroll: true })}>
              Delete
            </button>
          </li>
        ))}
      </ul>
    </Layout>
  )
}
