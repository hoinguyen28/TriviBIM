export type Role = 'manager' | 'checker' | 'engineer' | 'viewer'
export type VersionStatus = 'Uploaded' | 'Parsing' | 'Parsed' | 'Failed'

export interface Account { userId: string; username: string; displayName: string; password: string }
export interface Project { id: string; name: string; description: string; role: Role; modelCount: number }
export interface Model { id: string; name: string; versionCount: number; latestVersion: Version | null }
export interface Version {
  id: string; modelId: string; number: number; fileName: string; sizeInBytes: number; note: string
  status: VersionStatus; parseErrorMessage: string | null
}
export interface Member { userId: string; username: string; displayName: string; role: Role }
export interface UserItem { userId: string; username: string; displayName: string; isAdmin: boolean; isDisabled: boolean }
export interface Device { tokenId: string; deviceName: string; createdAt: string; expiresAt: string }
