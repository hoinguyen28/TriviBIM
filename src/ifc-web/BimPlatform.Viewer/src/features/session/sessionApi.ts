import { request } from '../../shared/api/request'

export type Profile = { userId: string; username: string; displayName: string; isAdmin: boolean }

export const sessionApi = {
  me: (signal?: AbortSignal) => request<Profile>('/auth/me', { signal, expects401: true }),
  signIn: (username: string, password: string) =>
    request<Profile>('/auth/login', { method: 'POST', body: { username, password }, expects401: true }),
  signOut: () => request('/auth/logout', { method: 'POST', expects401: true }),
}
