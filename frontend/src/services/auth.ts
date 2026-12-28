import {
  onAuthStateChanged,
  signInWithEmailAndPassword,
  signOut,
  type User,
} from 'firebase/auth'
import { getFirebaseAuth } from './firebase'

export class AuthConfigurationError extends Error {
  constructor(message: string) {
    super(message)
    this.name = 'AuthConfigurationError'
  }
}

export class AuthPermissionError extends Error {
  constructor(message: string) {
    super(message)
    this.name = 'AuthPermissionError'
  }
}

let authReadyPromise: Promise<void> | null = null
let authStateSubscribers = new Set<(user: User | null) => void>()

function notifyAuthSubscribers(user: User | null): void {
  for (const subscriber of authStateSubscribers) {
    subscriber(user)
  }
}

export function subscribeAuthState(callback: (user: User | null) => void): () => void {
  authStateSubscribers.add(callback)
  return () => {
    authStateSubscribers.delete(callback)
  }
}

export function waitForAuthReady(): Promise<void> {
  if (!authReadyPromise) {
    authReadyPromise = new Promise((resolve) => {
      const auth = getFirebaseAuth()
      const unsubscribe = onAuthStateChanged(auth, (user) => {
        notifyAuthSubscribers(user)
        resolve()
        unsubscribe()
        onAuthStateChanged(auth, notifyAuthSubscribers)
      })
    })
  }
  return authReadyPromise
}

export function getCurrentUser(): User | null {
  return getFirebaseAuth().currentUser
}

export async function signInAdminWithEmail(email: string, password: string): Promise<User> {
  const credential = await signInWithEmailAndPassword(getFirebaseAuth(), email.trim(), password)
  const isAdmin = await userHasAdminClaim(credential.user, true)
  if (!isAdmin) {
    await signOut(getFirebaseAuth())
    throw new AuthPermissionError('Esta cuenta no tiene permisos de administrador.')
  }
  return credential.user
}

export async function signOutAdmin(): Promise<void> {
  await signOut(getFirebaseAuth())
}

export async function getAdminIdToken(forceRefresh = false): Promise<string | null> {
  const user = getCurrentUser()
  if (!user) {
    return null
  }
  return user.getIdToken(forceRefresh)
}

export async function userHasAdminClaim(user: User | null, forceRefresh = false): Promise<boolean> {
  if (!user) {
    return false
  }
  const token = await user.getIdTokenResult(forceRefresh)
  return token.claims.admin === true
}

export async function currentUserIsAdmin(forceRefresh = false): Promise<boolean> {
  return userHasAdminClaim(getCurrentUser(), forceRefresh)
}
