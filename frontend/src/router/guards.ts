import type { NavigationGuardWithThis } from 'vue-router'
import {
  currentUserIsAdmin,
  getCurrentUser,
  signOutAdmin,
  waitForAuthReady,
} from '../services/auth'

export const adminModerationGuard: NavigationGuardWithThis<undefined> = async (_to, _from, next) => {
  try {
    await waitForAuthReady()
  } catch {
    next({ name: 'admin-login', query: { error: 'config' } })
    return
  }

  const user = getCurrentUser()
  if (!user) {
    next({ name: 'admin-login', query: { redirect: '/admin/moderation' } })
    return
  }

  const isAdmin = await currentUserIsAdmin(true)
  if (!isAdmin) {
    await signOutAdmin()
    next({ name: 'admin-login', query: { error: 'forbidden' } })
    return
  }

  next()
}

export const adminLoginGuard: NavigationGuardWithThis<undefined> = async (_to, _from, next) => {
  try {
    await waitForAuthReady()
  } catch {
    next()
    return
  }

  const user = getCurrentUser()
  if (!user) {
    next()
    return
  }

  const isAdmin = await currentUserIsAdmin(true)
  if (isAdmin) {
    next({ name: 'admin-moderation' })
    return
  }

  await signOutAdmin()
  next()
}
