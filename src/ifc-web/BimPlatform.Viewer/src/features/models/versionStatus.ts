import type { TextKey } from '../../i18n'

export type VersionStatus = 'Uploaded' | 'Parsing' | 'Parsed' | 'Failed'

export const statusText: Record<VersionStatus, TextKey> = {
  Uploaded: 'statusWaiting', Parsing: 'statusReading', Parsed: 'statusReady', Failed: 'statusFailed',
}

/** The status will change without anybody doing anything. */
export const isUnderWay = (status: VersionStatus) => status === 'Uploaded' || status === 'Parsing'
