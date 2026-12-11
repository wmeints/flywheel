<script setup lang="ts">
import { Link, usePage } from '@inertiajs/vue3'
import { computed } from 'vue'
import type { SharedProps } from '../types'

const page = usePage<SharedProps>()
const success = computed(() => page.flash?.success as string | undefined)
</script>

<template>
  <div class="shell">
    <header>
      <strong>{{ page.props.app.name }} · {{ page.props.app.frontend }}</strong>
      <nav>
        <Link href="/" :class="{ active: page.url === '/' }">Home</Link>
        <Link href="/todos" :class="{ active: page.url.startsWith('/todos') }">Todos</Link>
      </nav>
    </header>
    <p v-if="success" class="flash" role="status">{{ success }}</p>
    <main><slot /></main>
  </div>
</template>
