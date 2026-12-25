import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { HashRouter, Routes, Route, Navigate } from 'react-router-dom'
import { AuthProvider } from './contexts/AuthContext'
import PrivateRoute from './components/PrivateRoute'
import LoginPage from './pages/LoginPage'
import ProjectsPage from './pages/ProjectsPage'
import FilesPage from './pages/FilesPage'
import ViewerPage from './pages/ViewerPage'
import LocalViewerPage from './pages/LocalViewerPage'
import { isStatic } from './mode'

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <AuthProvider>
      <HashRouter>
        <Routes>
          <Route path="/local-viewer" element={<LocalViewerPage />} />
          {!isStatic && (
            <>
              <Route path="/login" element={<LoginPage />} />
              <Route element={<PrivateRoute />}>
                <Route path="/projects" element={<ProjectsPage />} />
                <Route path="/projects/:projectId/files" element={<FilesPage />} />
                <Route path="/viewer/:ifcFileId" element={<ViewerPage />} />
              </Route>
            </>
          )}
          <Route path="*" element={<Navigate to={isStatic ? '/local-viewer' : '/projects'} replace />} />
        </Routes>
      </HashRouter>
    </AuthProvider>
  </StrictMode>
)
