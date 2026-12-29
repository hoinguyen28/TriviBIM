import { request } from '../../shared/api/request'

export type User = { userId: string; username: string; displayName: string; isAdmin: boolean; isDisabled: boolean }

export const usersApi = {
  list: (signal?: AbortSignal) => request<User[]>('/users', { signal }),
  create: (user: { username: string; displayName: string; password: string; isAdmin: boolean }) =>
    request('/users', { method: 'POST', body: user }),
  update: (userId: string, change: { displayName: string; isAdmin: boolean; isDisabled: boolean }) =>
    request(`/users/${userId}`, { method: 'PUT', body: change }),
  resetPassword: (userId: string, newPassword: string) =>
    request(`/users/${userId}/reset-password`, { method: 'POST', body: { newPassword } }),
}
