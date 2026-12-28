<script setup lang="ts">
import { onUnmounted, ref, watch } from 'vue'
import { RouterLink, RouterView, useRoute } from 'vue-router'
import peñaMadridLogo from '../assets/penamadrid.svg'

const route = useRoute()
const mobileNavOpen = ref(false)

const navLinkClass =
  'block rounded-md px-3 py-2 text-slate-300 transition hover:bg-canalla-azul-muted/50 hover:text-white md:inline-block md:py-1.5'

function closeMobileNav(): void {
  mobileNavOpen.value = false
}

function toggleMobileNav(): void {
  mobileNavOpen.value = !mobileNavOpen.value
}

watch(
  () => route.fullPath,
  () => {
    closeMobileNav()
  },
)

function onKeydown(event: KeyboardEvent): void {
  if (event.key === 'Escape') {
    closeMobileNav()
  }
}

watch(mobileNavOpen, (open) => {
  if (open) {
    window.addEventListener('keydown', onKeydown)
  } else {
    window.removeEventListener('keydown', onKeydown)
  }
})

onUnmounted(() => {
  window.removeEventListener('keydown', onKeydown)
})
</script>

<template>
  <div class="flex min-h-0 flex-1 flex-col overflow-visible">
    <header class="relative z-20 shrink-0 overflow-visible border-b border-canalla-azul-muted/60 bg-canalla-azul/90 backdrop-blur">
      <div
        class="relative mx-auto flex max-w-6xl items-center justify-between gap-3 px-4 py-3 md:px-8 lg:px-12">
        <RouterLink
          to="/"
          class="z-10 max-w-[38%] min-w-0 text-base font-semibold tracking-tight text-canalla-amarillo sm:max-w-none sm:text-lg"
          @click="closeMobileNav">
          Canallas x Madrid
        </RouterLink>

        <div class="z-10 flex items-center gap-3">
        <button
          type="button"
          class="inline-flex items-center justify-center rounded-md border border-canalla-azul-muted/60 p-2 text-canalla-amarillo transition hover:bg-canalla-azul-muted/40 md:hidden"
          :aria-expanded="mobileNavOpen"
          aria-controls="public-nav-mobile"
          :aria-label="mobileNavOpen ? 'Cerrar menú de navegación' : 'Abrir menú de navegación'"
          @click="toggleMobileNav">
          <svg
            v-if="!mobileNavOpen"
            class="h-6 w-6"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            stroke-width="2"
            stroke-linecap="round"
            aria-hidden="true">
            <path d="M4 7h16M4 12h16M4 17h16" />
          </svg>
          <svg
            v-else
            class="h-6 w-6"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            stroke-width="2"
            stroke-linecap="round"
            aria-hidden="true">
            <path d="M6 6l12 12M18 6 6 18" />
          </svg>
        </button>

        <nav
          id="public-nav"
          class="hidden items-center gap-4 text-sm font-medium md:flex"
          aria-label="Principal">
          <RouterLink
            to="/"
            :class="navLinkClass"
            active-class="bg-canalla-azul-muted/60 text-canalla-amarillo">
            Mapa Canalla
          </RouterLink>
          <RouterLink
            to="/upload"
            :class="navLinkClass"
            active-class="bg-canalla-azul-muted/60 text-canalla-amarillo">
            Subir foto
          </RouterLink>
        </nav>
        </div>
      </div>

      <RouterLink
        to="/"
        class="absolute bottom-0 left-1/2 z-30 -translate-x-1/2 translate-y-[50%]"
        @click="closeMobileNav">
        <span
          class="block size-[4.5rem] overflow-hidden rounded-full shadow-[0_4px_16px_rgba(0,0,0,0.4)] sm:size-24 md:size-[6.25rem]">
          <img
            :src="peñaMadridLogo"
            alt="Peña Madrid"
            class="size-full scale-[1.06] object-cover"
          />
        </span>
      </RouterLink>

      <nav
        v-show="mobileNavOpen"
        id="public-nav-mobile"
        class="border-t border-canalla-azul-muted/50 bg-canalla-azul px-4 py-3 md:hidden"
        aria-label="Principal">
        <ul class="mx-auto flex max-w-6xl flex-col gap-1">
          <li>
            <RouterLink
              to="/"
              :class="navLinkClass"
              active-class="bg-canalla-azul-muted/60 text-canalla-amarillo"
              @click="closeMobileNav">
              Mapa Canallas
            </RouterLink>
          </li>
          <li>
            <RouterLink
              to="/upload"
              :class="navLinkClass"
              active-class="bg-canalla-azul-muted/60 text-canalla-amarillo"
              @click="closeMobileNav">
              Subir foto
            </RouterLink>
          </li>
        </ul>
      </nav>
    </header>

    <main class="flex min-h-0 flex-1 flex-col pt-12 sm:pt-16 md:px-8 md:pt-[4.5rem] lg:px-12">
      <RouterView />
    </main>
  </div>
</template>
