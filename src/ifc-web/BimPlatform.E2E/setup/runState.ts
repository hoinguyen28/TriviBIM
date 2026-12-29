import type { ServerInfo } from './server.ts'

/** What the setup of the run tells the test workers. */
export interface RunState { runFolder: string; postgresPort: number; server: ServerInfo }

const key = 'BIMPLATFORM_E2E_STATE'

export function saveRunState(state: RunState): void {
  process.env[key] = JSON.stringify(state)
}

export function readRunState(): RunState {
  return JSON.parse(process.env[key]!) as RunState
}
