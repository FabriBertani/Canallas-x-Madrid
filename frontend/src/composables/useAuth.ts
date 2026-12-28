import { onMounted, onUnmounted, ref, shallowRef } from 'vue'
import type { User } from 'firebase/auth'
import {
  currentUserIsAdmin,
  subscribeAuthState,
  waitForAuthReady,
} from '../services/auth'

export function useAuth() {
  const ready = ref(false)
  const user = shallowRef<User | null>(null)
  const isAdmin = ref(false)

  let unsubscribe: (() => void) | null = null

  async function syncAdminClaim(): Promise<void> {
    isAdmin.value = await currentUserIsAdmin(true)
  }

  onMounted(async () => {
    await waitForAuthReady()
    ready.value = true
    unsubscribe = subscribeAuthState((nextUser) => {
      user.value = nextUser
      void syncAdminClaim()
    })
    user.value = (await import('../services/auth')).getCurrentUser()
    await syncAdminClaim()
  })

  onUnmounted(() => {
    unsubscribe?.()
  })

  return {
    ready,
    user,
    isAdmin,
    refreshAdminClaim: syncAdminClaim,
  }
}
