<script setup lang="ts">
import { RouterLink } from 'vue-router'
</script>

<template>
  <main
    class="flex flex-1 flex-col items-center justify-center px-4 text-center text-slate-100 md:px-8 lg:px-12"
  >
    <h1 class="text-3xl font-semibold">404</h1>
    <p class="mt-2 text-slate-400">Esta ruta no existe.</p>
    <RouterLink
      to="/"
      class="mt-6 rounded-md bg-canalla-amarillo px-4 py-2 text-sm font-medium text-canalla-azul hover:bg-canalla-amarillo-hover"
    >
      Volver al mapa
    </RouterLink>
  </main>
</template>
