import { Navigate, Route, Routes } from 'react-router-dom'
import { AccountPage } from '../features/account/AccountPage'
import { MembersPage } from '../features/members/MembersPage'
import { ProjectPage } from '../features/models/ProjectPage'
import { ModelViewPage } from '../features/modelView/ModelViewPage'
import { ProjectsPage } from '../features/projects/ProjectsPage'
import { LoginPage } from '../features/session/LoginPage'
import { RequireSession } from '../features/session/RequireSession'
import { HOME } from '../features/session/returnAddress'
import { UsersPage } from '../features/users/UsersPage'
import { ModelPage } from '../features/versions/ModelPage'
import { LocalViewer } from './LocalViewer'

export function AppRoutes() {
  return (
    <Routes>
      <Route path="/local-viewer" element={<LocalViewer />} />
      <Route path="/login" element={<LoginPage />} />
      <Route element={<RequireSession />}>
        <Route path="/projects" element={<ProjectsPage />} />
        <Route path="/projects/:projectId" element={<ProjectPage />} />
        <Route path="/projects/:projectId/members" element={<MembersPage />} />
        <Route path="/projects/:projectId/models/:modelId" element={<ModelPage />} />
        <Route path="/projects/:projectId/models/:modelId/versions/:versionId" element={<ModelViewPage />} />
        <Route path="/users" element={<UsersPage />} />
        <Route path="/account" element={<AccountPage />} />
      </Route>
      <Route path="*" element={<Navigate to={HOME} replace />} />
    </Routes>
  )
}
