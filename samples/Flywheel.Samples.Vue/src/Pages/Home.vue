<script setup lang="ts">
import { Deferred, router } from '@inertiajs/vue3'
import Layout from '../Layouts/Layout.vue'
import type { TodoStats } from '../types'

defineProps<{ serverTime: string; stats?: TodoStats }>()
</script>

<template>
  <Layout>
    <h1>ASP.NET Core minimal APIs + Vue</h1>
    <p>
      Server time: <time data-testid="server-time">{{ serverTime }}</time>
      {{ ' ' }}
      <button @click="router.reload({ only: ['serverTime'] })">Refresh (partial reload)</button>
    </p>
    <section class="card">
      <h2>Stats (deferred prop)</h2>
      <Deferred data="stats">
        <template #fallback><p>Loading stats…</p></template>
        <p data-testid="stats">{{ stats?.done }} of {{ stats?.total }} todos done</p>
      </Deferred>
    </section>
  </Layout>
</template>
