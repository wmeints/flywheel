<script setup lang="ts">
import { router, useForm } from '@inertiajs/vue3'
import Layout from '../../Layouts/Layout.vue'
import type { Todo } from '../../types'

defineProps<{ todos: Todo[] }>()

const form = useForm({ title: '' })

function submit() {
  form.post('/todos', { preserveScroll: true, onSuccess: () => form.reset() })
}
</script>

<template>
  <Layout>
    <h1>Todos</h1>
    <form class="card" @submit.prevent="submit">
      <label for="title">New todo</label>
      <input id="title" v-model="form.title" />
      <button type="submit" :disabled="form.processing">Add</button>
      <p v-if="form.errors.title" class="error">{{ form.errors.title }}</p>
    </form>
    <ul class="todos">
      <li v-for="todo in todos" :key="todo.id" :class="{ done: todo.done }">
        <label>
          <input
            type="checkbox"
            :checked="todo.done"
            @change="router.put(`/todos/${todo.id}/toggle`, {}, { preserveScroll: true })"
          />
          {{ todo.title }}
        </label>
        <button class="link" @click="router.delete(`/todos/${todo.id}`, { preserveScroll: true })">Delete</button>
      </li>
    </ul>
  </Layout>
</template>
