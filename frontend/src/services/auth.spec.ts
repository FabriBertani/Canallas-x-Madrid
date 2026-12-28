import { beforeEach, describe, expect, it, vi } from 'vitest'

const getIdTokenResult = vi.fn()
const getIdToken = vi.fn()
const signInWithEmailAndPassword = vi.fn()
const signOut = vi.fn()

const authState = {
  currentUser: {
    getIdTokenResult,
    getIdToken,
    uid: 'admin-uid',
  },
}

vi.mock('firebase/auth', () => ({
  onAuthStateChanged: vi.fn((_auth, callback: (user: unknown) => void) => {
    callback(authState.currentUser)
    return vi.fn()
  }),
  signInWithEmailAndPassword: (...args: unknown[]) => signInWithEmailAndPassword(...args),
  signOut: (...args: unknown[]) => signOut(...args),
}))

vi.mock('./firebase', () => ({
  getFirebaseAuth: () => authState,
}))

describe('auth service', () => {
  beforeEach(() => {
    getIdTokenResult.mockReset()
    getIdToken.mockReset()
    signInWithEmailAndPassword.mockReset()
    signOut.mockReset()
  })

  it('detects admin custom claim from refreshed ID token', async () => {
    getIdTokenResult.mockResolvedValue({ claims: { admin: true } })
    const { userHasAdminClaim } = await import('./auth')
    await expect(userHasAdminClaim(authState.currentUser as never, true)).resolves.toBe(true)
  })

  it('signs out non-admin accounts after login', async () => {
    signInWithEmailAndPassword.mockResolvedValue({ user: authState.currentUser })
    getIdTokenResult.mockResolvedValue({ claims: { admin: false } })
    const { signInAdminWithEmail, AuthPermissionError } = await import('./auth')
    await expect(signInAdminWithEmail('a@b.com', 'secret')).rejects.toBeInstanceOf(
      AuthPermissionError,
    )
    expect(signOut).toHaveBeenCalled()
  })

  it('returns ID token for API bearer usage', async () => {
    getIdToken.mockResolvedValue('jwt-token')
    const { getAdminIdToken } = await import('./auth')
    await expect(getAdminIdToken(false)).resolves.toBe('jwt-token')
  })
})
