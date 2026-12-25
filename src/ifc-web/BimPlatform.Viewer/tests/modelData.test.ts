import { describe, expect, it } from 'vitest'
import type { ItemData, SpatialTreeItem } from '@thatopen/fragments'
import { buildTree, filterTree, findPath, prettyCategory, toElementDetails } from '../src/viewer/engine/modelData'
import { entriesToEvict } from '../src/viewer/engine/modelCache'
import { isIfc } from '../src/viewer/engine/convert'
import { formatLength } from '../src/viewer/engine/measure'
import { catalogs } from '../src/i18n'

const level = (category: string, ...items: SpatialTreeItem[]): SpatialTreeItem => ({ category, localId: null, children: items })
const item = (localId: number, ...children: SpatialTreeItem[]): SpatialTreeItem => ({ category: null, localId, children })

const tree = buildTree(
  level('IFCPROJECT', item(1, level('IFCBUILDING', item(2,
    level('IFCBUILDINGSTOREY', item(3, level('IFCWALL', item(10), item(11)), level('IFCDOOR', item(12))), item(4)))))),
  new Map([[1, 'Dự án'], [3, '1階'], [10, 'Tường A'], [12, 'Cửa']]),
)

describe('model tree', () => {
  it('groups the elements of a storey by category', () => {
    const storey = tree[0].children[0].children[0]
    expect(storey.label).toBe('1階')
    expect(storey.children.map((c) => [c.category, c.children.length])).toEqual([['IFCDOOR', 1], ['IFCWALL', 2]])
    expect([...storey.ids].sort((a, b) => a - b)).toEqual([3, 10, 11, 12])
  })
  it('gives every node its own key', () => {
    const keys: string[] = []
    const walk = (nodes: typeof tree) => nodes.forEach((n) => { keys.push(n.key); walk(n.children) })
    walk(tree)
    expect(new Set(keys).size).toBe(keys.length)
  })
  it('falls back to the id when an element has no name', () => {
    expect(JSON.stringify(tree)).toContain('"IfcWall #11"')
  })
  it('finds the branch of an element', () => {
    const path = findPath(tree, 11)
    expect(path).toHaveLength(5)
    expect(findPath(tree, 999)).toEqual([])
  })
  it('keeps only the branches that match a search', () => {
    const [project] = filterTree(tree, 'tường a')
    const storeys = project.children[0].children
    expect(storeys).toHaveLength(1)
    expect(storeys[0].children.map((c) => c.category)).toEqual(['IFCWALL'])
    expect(storeys[0].children[0].children.map((c) => c.localId)).toEqual([10])
  })
})

describe('element details', () => {
  const value = (v: unknown) => ({ value: v })
  const labels = { attributes: 'General', type: 'Type', materials: 'Materials' }
  const set = (name: string, prop: string, v: unknown): ItemData => ({
    _category: value('IFCPROPERTYSET'), Name: value(name),
    HasProperties: [{ Name: value(prop), NominalValue: value(v) }] as ItemData[],
  })
  const layers: ItemData = {
    _category: value('IFCMATERIALLAYERSET'),
    MaterialLayers: [{ _category: value('IFCMATERIALLAYER'), LayerThickness: value(150),
      Material: [{ _category: value('IFCMATERIAL'), Name: value('RC') }] as ItemData[] }] as ItemData[],
  }
  const type: ItemData = {
    _category: value('IFCWALLTYPE'), Name: value('W150'),
    HasPropertySets: [set('Pset_Type', 'IsExternal', false)], HasAssociations: [layers],
  }

  it('separates the type from the property sets and keeps false and zero', () => {
    const details = toElementDetails(
      { _guid: value('abc'), Name: value('Wall'), IsDefinedBy: [type, set('Pset_A', 'Offset', 0)] }, 'IFCWALL', '1F', labels)
    const sets = Object.fromEntries(details.propertySets.map((s) => [s.setName, s.properties]))
    expect(sets.General[0]).toEqual({ name: 'GlobalId', value: 'abc' })
    expect(sets.Pset_A).toEqual([{ name: 'Offset', value: '0' }])
    expect(sets['Type: Pset_Type']).toEqual([{ name: 'IsExternal', value: 'false' }])
    expect(sets.Materials).toEqual([{ name: '1', value: 'RC (150)' }])
    expect(details.ifcType).toBe('IfcWall')
  })
})

describe('helpers', () => {
  it('evicts the oldest models once the limit is passed', () => {
    const entry = (name: string, lastModified: number) => ({ name, size: 40, lastModified })
    expect(entriesToEvict([entry('old', 1), entry('new', 3), entry('mid', 2)], 100)).toEqual(['old'])
  })
  it('recognises IFC files by content', () => {
    const bytes = (text: string) => new TextEncoder().encode(text).buffer as ArrayBuffer
    expect(isIfc(bytes('ISO-10303-21;\nHEADER;'))).toBe(true)
    expect(isIfc(bytes('PK\u0003\u0004'))).toBe(false)
  })
  it('formats lengths in millimetres', () => expect(formatLength(12.3456)).toBe('12 346 mm'))
  it('names unknown categories readably', () => {
    expect(prettyCategory('IFCWALL')).toBe('IfcWall')
    expect(prettyCategory('IFCWALLSTANDARDCASE')).toBe('IfcWallStandardCase')
  })
  it('has the same texts in both languages', () =>
    expect(Object.keys(catalogs.en).sort()).toEqual(Object.keys(catalogs.vi).sort()))
})
