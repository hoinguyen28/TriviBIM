type Id = { id: string }

export const addresses = {
  signIn: '/login',
  projects: '/projects',
  project: (project: Id) => `/projects/${project.id}`,
  members: (project: Id) => `/projects/${project.id}/members`,
  model: (project: Id, model: Id) => `/projects/${project.id}/models/${model.id}`,
  version: (project: Id, model: Id, version: Id) => `/projects/${project.id}/models/${model.id}/versions/${version.id}`,
  accounts: '/users',
  account: '/account',
  localViewer: '/local-viewer',
}
