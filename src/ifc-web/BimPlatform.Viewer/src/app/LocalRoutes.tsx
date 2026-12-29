import { Navigate, Route, Routes } from 'react-router-dom'
import { LocalViewer } from './LocalViewer'

/** The static build: local files only. */
export function LocalRoutes() {
  return (
    <Routes>
      <Route path="/local-viewer" element={<LocalViewer />} />
      <Route path="*" element={<Navigate to="/local-viewer" replace />} />
    </Routes>
  )
}
