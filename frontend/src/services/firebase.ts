import { getApp, getApps, initializeApp, type FirebaseApp } from 'firebase/app'
import { getAuth, type Auth } from 'firebase/auth'
import { getFirebaseClientConfig } from '../config/environment'

let appInstance: FirebaseApp | null = null

export function getFirebaseApp(): FirebaseApp {
  if (appInstance) {
    return appInstance
  }
  if (getApps().length > 0) {
    appInstance = getApp()
    return appInstance
  }

  const config = getFirebaseClientConfig()
  if (!config) {
    throw new Error(
      'Firebase no está configurado. Define VITE_FIREBASE_API_KEY, AUTH_DOMAIN, PROJECT_ID y APP_ID.',
    )
  }

  appInstance = initializeApp(config)
  return appInstance
}

export function getFirebaseAuth(): Auth {
  return getAuth(getFirebaseApp())
}
