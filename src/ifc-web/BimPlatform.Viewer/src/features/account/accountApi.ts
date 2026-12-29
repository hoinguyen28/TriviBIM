import { request } from '../../shared/api/request'

export type Device = { tokenId: string; deviceName: string; createdAt: string; expiresAt: string }

export const accountApi = {
  devices: (signal?: AbortSignal) => request<Device[]>('/auth/tokens', { signal }),
  removeDevice: (tokenId: string) => request(`/auth/tokens/${tokenId}`, { method: 'DELETE' }),
  changePassword: (currentPassword: string, newPassword: string) =>
    request('/auth/change-password', { method: 'POST', body: { currentPassword, newPassword } }),
}
