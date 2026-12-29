import { useRef, useState } from 'react'
import { useI18n } from '../../i18n'
import type { Failure } from '../../shared/api/describeError'
import { useSubmit } from '../../shared/hooks/useSubmit'
import { Alert } from '../../shared/ui/Alert'
import { PROJECT_ROLES, roleText, type ProjectRole } from '../projects/projectRole'
import { membersApi, type Member } from './membersApi'

type Props = { projectId: string; member: Member; onDone: () => void; onRefused: (failure: Failure) => void }

export function RoleSelect({ projectId, member, onDone, onRefused }: Props) {
  const { t } = useI18n()
  const wanted = useRef(member.role)
  // Belongs to this answer of the server: the next one shows what was really saved.
  const [chosen, setChosen] = useState<{ member: Member; role: ProjectRole } | null>(null)
  const saving = useSubmit({
    // One after the other: the last choice has to win.
    send: async () => {
      let sent: ProjectRole
      do {
        sent = wanted.current
        await membersApi.setRole(projectId, member.userId, sent)
      } while (wanted.current !== sent)
    },
    texts: { status: { 409: 'lastManager' } },
    onDone,
    onRefused,
  })

  const choose = (role: ProjectRole) => {
    wanted.current = role
    setChosen({ member, role })
    void saving.submit()
  }

  const shown = chosen?.member === member && !saving.alert ? chosen.role : member.role
  return (
    <>
      <select aria-label={t('roleOf', { name: member.username })} value={shown} onChange={(event) => choose(event.target.value as ProjectRole)}>
        {PROJECT_ROLES.map((role) => <option key={role} value={role}>{t(roleText[role])}</option>)}
      </select>
      <Alert text={saving.alert} />
    </>
  )
}
