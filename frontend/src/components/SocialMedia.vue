<script setup lang="ts">
import instagramLogo from '../assets/instagram.svg'
import facebookLogo from '../assets/facebook.svg'
import discordLogo from '../assets/discord.svg'
</script>

<template>
  <div
    class="flex shrink-0 flex-col items-center gap-3 border-t border-canalla-amarillo/60 bg-canalla-amarillo/90 px-4 py-4 text-center text-canalla-azul-muted/90 md:px-8 lg:px-12"
  >
    <p class="m-0 text-base font-semibold sm:text-lg">Seguinos en nuestras redes</p>
    <div class="flex items-center justify-center gap-4">
      <a
        href="https://www.instagram.com/madrid_canalla/"
        target="_blank"
        rel="noopener noreferrer"
      >
        <img
          class="h-8 w-8"
          :src="instagramLogo"
          alt="Instagram"
        />
      </a>
      <a
        href="https://www.facebook.com/penamadridcanalla/"
        target="_blank"
        rel="noopener noreferrer"
      >
        <img
          class="h-8 w-8"
          :src="facebookLogo"
          alt="Facebook"
        />
      </a>
      <a
        href="https://discord.gg/kVueTvzAu"
        target="_blank"
        rel="noopener noreferrer"
      >
        <img
          class="h-8 w-8"
          :src="discordLogo"
          alt="Discord"
        />
      </a>
    </div>
  </div>
</template>
