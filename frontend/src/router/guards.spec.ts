import { beforeEach, describe, expect, it, vi } from 'vitest'

const authMocks = vi.hoisted(() => ({
  waitForAuthReady: vi.fn(),
  getCurrentUser: vi.fn(),
  currentUserIsAdmin: vi.fn(),
  signOutAdmin: vi.fn(),
}))

vi.mock('../services/auth', () => ({
  waitForAuthReady: authMocks.waitForAuthReady,
  getCurrentUser: authMocks.getCurrentUser,
  currentUserIsAdmin: authMocks.currentUserIsAdmin,
  signOutAdmin: authMocks.signOutAdmin,
}))

import { adminLoginGuard, adminModerationGuard } from './guards'

describe('admin route guards', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    authMocks.waitForAuthReady.mockResolvedValue(undefined)
    authMocks.signOutAdmin.mockResolvedValue(undefined)
  })

  it('redirects unauthenticated users to login', async () => {
    authMocks.getCurrentUser.mockReturnValue(null)
    const next = vi.fn()
    await adminModerationGuard(
      { fullPath: '/admin/moderation' } as never,
      {} as never,
      next,
    )
    expect(next).toHaveBeenCalledWith({
      name: 'admin-login',
      query: { redirect: '/admin/moderation' },
    })
    expect(authMocks.signOutAdmin).not.toHaveBeenCalled()
  })

  it('blocks authenticated users without admin claim', async () => {
    authMocks.getCurrentUser.mockReturnValue({ uid: 'u1' })
    authMocks.currentUserIsAdmin.mockResolvedValue(false)
    const next = vi.fn()
    await adminModerationGuard({} as never, {} as never, next)
    expect(authMocks.signOutAdmin).toHaveBeenCalledOnce()
    expect(next).toHaveBeenCalledWith({
      name: 'admin-login',
      query: { error: 'forbidden' },
    })
  })

  it('allows administrators through moderation guard', async () => {
    authMocks.getCurrentUser.mockReturnValue({ uid: 'admin' })
    authMocks.currentUserIsAdmin.mockResolvedValue(true)
    const next = vi.fn()
    await adminModerationGuard({} as never, {} as never, next)
    expect(next).toHaveBeenCalledWith()
    expect(authMocks.signOutAdmin).not.toHaveBeenCalled()
  })

  it('redirects signed-in admins away from login', async () => {
    authMocks.getCurrentUser.mockReturnValue({ uid: 'admin' })
    authMocks.currentUserIsAdmin.mockResolvedValue(true)
    const next = vi.fn()
    await adminLoginGuard({} as never, {} as never, next)
    expect(next).toHaveBeenCalledWith({ name: 'admin-moderation' })
    expect(authMocks.signOutAdmin).not.toHaveBeenCalled()
  })

  it('signs out a signed-in user who is not an admin on the login page', async () => {
    authMocks.getCurrentUser.mockReturnValue({ uid: 'u1' })
    authMocks.currentUserIsAdmin.mockResolvedValue(false)
    const next = vi.fn()
    await adminLoginGuard({} as never, {} as never, next)
    expect(authMocks.signOutAdmin).toHaveBeenCalledOnce()
    expect(next).toHaveBeenCalledWith()
  })

  it('leaves the login page alone when nobody is signed in', async () => {
    authMocks.getCurrentUser.mockReturnValue(null)
    const next = vi.fn()
    await adminLoginGuard({} as never, {} as never, next)
    expect(authMocks.signOutAdmin).not.toHaveBeenCalled()
    expect(next).toHaveBeenCalledWith()
  })
})
