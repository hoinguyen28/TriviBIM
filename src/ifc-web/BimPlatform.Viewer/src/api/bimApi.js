const BASE = '/api/v1'

function getToken() {
  return localStorage.getItem('bim_token')
}

async function request(path, options = {}) {
  const token = getToken()
  const res = await fetch(`${BASE}${path}`, {
    ...options,
    headers: {
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(options.headers || {})
    }
  })
  if (!res.ok) {
    if (res.status === 401 && !path.endsWith('/auth/login')) {
      localStorage.removeItem('bim_token')
      localStorage.removeItem('bim_userId')
      window.location.hash = '#/login'
      return
    }
    const body = await res.json().catch(() => ({}))
    throw Object.assign(new Error(body.title || body.message || `HTTP ${res.status}`), { status: res.status, body })
  }
  if (res.status === 204) return null
  return res.json()
}

async function requestBlob(path) {
  const token = getToken()
  const res = await fetch(`${BASE}${path}`, {
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  })
  if (!res.ok) throw new Error(`HTTP ${res.status}`)
  return res.blob()
}

export const auth = {
  login: async (username, password) => {
    const data = await request('/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, password })
    })
    localStorage.setItem('bim_token', data.token)
    localStorage.setItem('bim_userId', data.userId)
    return data
  },
  logout: () => {
    localStorage.removeItem('bim_token')
    localStorage.removeItem('bim_userId')
  },
  isLoggedIn: () => !!getToken(),
  getUserId: () => localStorage.getItem('bim_userId')
}

export const projects = {
  list: () => request('/projects'),
  get: (id) => request(`/projects/${id}`),
  create: (name, description) =>
    request('/projects', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ name, description })
    }),
  delete: (id) => request(`/projects/${id}`, { method: 'DELETE' })
}

export const ifcFiles = {
  list: (projectId) => request(`/projects/${projectId}/ifc-files`),
  get: (projectId, id) => request(`/projects/${projectId}/ifc-files/${id}`),
  upload: (projectId, file) => {
    const form = new FormData()
    form.append('file', file)
    return request(`/projects/${projectId}/ifc-files`, { method: 'POST', body: form })
  },
  delete: (projectId, id) =>
    request(`/projects/${projectId}/ifc-files/${id}`, { method: 'DELETE' }),
  downloadBlob: (projectId, id) =>
    requestBlob(`/projects/${projectId}/ifc-files/${id}/download`)
}

export const ifcModels = {
  get: (ifcFileId) => request(`/ifc-files/${ifcFileId}/model`),
  getElements: (ifcFileId, { type, storey, search, globalId, page = 1, pageSize = 50 } = {}) => {
    const params = new URLSearchParams()
    if (type) params.set('type', type)
    if (storey) params.set('storey', storey)
    if (search) params.set('search', search)
    if (globalId) params.set('globalId', globalId)
    params.set('page', page)
    params.set('pageSize', pageSize)
    return request(`/ifc-files/${ifcFileId}/model/elements?${params}`)
  }
}

export const ifcElements = {
  getDetail: (elementId) => request(`/elements/${elementId}`)
}
