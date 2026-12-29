import { spawn } from 'node:child_process'

/** Runs a program to its end. Its output is not read when it leaves a server behind, which would keep the pipes open. */
export function run(file: string, args: string[], options: { input?: string; readOutput?: boolean; env?: NodeJS.ProcessEnv; cwd?: string } = {}): Promise<string> {
  const { input, readOutput = true, env, cwd } = options
  return new Promise((done, fail) => {
    const program = spawn(file, args, {
      env: env ?? process.env, cwd, windowsHide: true,
      stdio: readOutput ? 'pipe' : 'ignore',
    })
    let output = ''
    program.stdout?.on('data', (data) => { output += data })
    program.stderr?.on('data', (data) => { output += data })
    program.stdin?.end(input ?? '')
    const limit = setTimeout(() => program.kill(), 90_000)
    program.on('error', fail)
    program.on(readOutput ? 'close' : 'exit', (code) => {
      clearTimeout(limit)
      if (code === 0) done(output)
      else fail(new Error(`${file} ended with ${code}.\n${output}`))
    })
  })
}
