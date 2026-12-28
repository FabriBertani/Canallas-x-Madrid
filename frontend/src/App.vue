<script setup lang="ts">
import { RouterView } from 'vue-router'
import SocialMedia from './components/SocialMedia.vue'
import SiteFooter from './components/SiteFooter.vue'
</script>

<template>
  <div class="flex min-h-dvh flex-col bg-canalla-azul-dark text-slate-100">
    <div class="flex min-h-0 flex-1 flex-col">
      <RouterView />
    </div>
    <SocialMedia />
    <SiteFooter />
  </div>
</template>
