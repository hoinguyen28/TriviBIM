import { describe, expect, it } from 'vitest'
import { catalogs, translate, type TextKey } from '../src/i18n'
import common from '../src/shared/texts'
import viewer from '../src/viewer/texts'
import session from '../src/features/session/texts'
import projects from '../src/features/projects/texts'
import members from '../src/features/members/texts'
import models from '../src/features/models/texts'
import versions from '../src/features/versions/texts'
import modelView from '../src/features/modelView/texts'
import users from '../src/features/users/texts'
import account from '../src/features/account/texts'

const placeholders = (text: string) => (text.match(/\{\w+\}/g) ?? []).sort()

describe('texts', () => {
  it('have the same placeholders in both languages', () => {
    for (const key of Object.keys(catalogs.vi) as TextKey[]) {
      expect(placeholders(catalogs.en[key]), key).toEqual(placeholders(catalogs.vi[key]))
    }
  })

  it('of one feature never replace those of another', () => {
    const keys = [common, viewer, session, projects, members, models, versions, modelView, users, account]
      .flatMap((part) => Object.keys(part.vi))
    expect(keys.filter((key, i) => keys.indexOf(key) !== i)).toEqual([])
  })

  it('take values as they are, also when these look like placeholders', () => {
    expect(translate('en', 'deleteVersionQuestion', { number: 2, fileName: '{number} $& <b>.ifc' }))
      .toBe('Delete version 2, file "{number} $& <b>.ifc"? This cannot be undone.')
  })
})
