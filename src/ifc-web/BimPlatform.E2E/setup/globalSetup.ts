import { startCluster } from './postgresCluster.ts'
import { createRunFolder, removeRunFolder } from './runFolder.ts'
import { saveRunState } from './runState.ts'
import { Server } from './server.ts'

export const maxUploadBytes = 3_000_000

export default async function globalSetup(): Promise<() => Promise<void>> {
  const runFolder = await createRunFolder()
  try {
    const postgresPort = await startCluster(runFolder)
    const server = await Server.start(runFolder, postgresPort, { maxUploadBytes })
    saveRunState({ runFolder, postgresPort, server: server.info })
    return async () => {
      await server.stop()
      await removeRunFolder(runFolder)
    }
  } catch (error) {
    await removeRunFolder(runFolder)
    throw error
  }
}
