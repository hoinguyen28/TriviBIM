import type { ItemData, SpatialTreeItem } from '@thatopen/fragments'

export type TreeNode = {
  key: string
  label: string
  category: string
  localId: number | null
  /** Every element at or below this node, including itself. */
  ids: number[]
  children: TreeNode[]
}

export type PropertySet = { setName: string; properties: { name: string; value: string }[] }
export type ElementDetails = { name: string; ifcType: string; storeyName: string | null; propertySets: PropertySet[] }

const SPATIAL = /^IFC(PROJECT|SITE|BUILDING|BUILDINGSTOREY|SPACE|FACILITY|FACILITYPART|BRIDGE|ROAD|RAILWAY)$/

// The engine reports upper-case names; these are the multi-word ones a building model commonly holds.
const typeNames = new Map([
  'IfcBuildingStorey', 'IfcBuildingElementProxy', 'IfcBuildingElementPart', 'IfcElementAssembly', 'IfcWallStandardCase',
  'IfcCurtainWall', 'IfcStairFlight', 'IfcRampFlight', 'IfcFurnishingElement', 'IfcOpeningElement', 'IfcReinforcingBar',
  'IfcReinforcingMesh', 'IfcMechanicalFastener', 'IfcDiscreteAccessory', 'IfcTransportElement', 'IfcFlowTerminal',
  'IfcFlowSegment', 'IfcFlowFitting', 'IfcFlowController', 'IfcFlowMovingDevice', 'IfcFlowStorageDevice',
  'IfcFlowTreatmentDevice', 'IfcEnergyConversionDevice', 'IfcDistributionElement', 'IfcDistributionFlowElement',
  'IfcDistributionControlElement', 'IfcDistributionPort', 'IfcPipeSegment', 'IfcPipeFitting', 'IfcDuctSegment',
  'IfcDuctFitting', 'IfcCableCarrierSegment', 'IfcCableCarrierFitting', 'IfcCableSegment', 'IfcAirTerminal',
  'IfcSanitaryTerminal', 'IfcLightFixture', 'IfcElectricAppliance', 'IfcShadingDevice', 'IfcGeographicElement',
  'IfcCivilElement', 'IfcVirtualElement',
].map((name) => [name.toUpperCase(), name]))

export function prettyCategory(category: string | null): string {
  if (!category) return ''
  const known = typeNames.get(category)
  if (known) return known
  const rest = category.replace(/^IFC/i, '')
  return `Ifc${rest.charAt(0)}${rest.slice(1).toLowerCase()}`
}

/**
 * The engine alternates item levels with id-less category levels. Spatial levels are kept as
 * they are; elements are grouped by category so a storey with thousands of items stays usable.
 */
export function buildTree(root: SpatialTreeItem, names: Map<number, string>): TreeNode[] {
  const visit = (item: SpatialTreeItem, inherited: string | null, path: string): TreeNode[] => {
    const category = item.category ?? inherited
    const children = (item.children ?? []).flatMap((child, i) =>
      visit(child, item.localId === null ? category : null, `${path}/${i}`))
    if (item.localId === null) return children
    const label = names.get(item.localId) || `${prettyCategory(category)} #${item.localId}`
    const grouped = groupElements(children, path)
    return [{
      key: path,
      label,
      category: category ?? '',
      localId: item.localId,
      ids: [item.localId, ...grouped.flatMap((c) => c.ids)],
      children: grouped,
    }]
  }
  return visit(root, null, '')
}

function groupElements(nodes: TreeNode[], path: string): TreeNode[] {
  const spatial: TreeNode[] = []
  const groups = new Map<string, TreeNode[]>()
  for (const node of nodes) {
    if (SPATIAL.test(node.category)) spatial.push(node)
    else groups.set(node.category, [...(groups.get(node.category) ?? []), node])
  }
  const elements = [...groups].sort(([a], [b]) => a.localeCompare(b)).map(([category, children]) => ({
    key: `${path}/${category}`,
    label: prettyCategory(category),
    category,
    localId: null,
    ids: children.flatMap((c) => c.ids),
    children,
  }))
  return [...spatial, ...elements]
}

/** Keys from the root down to the element, so the tree can open that branch. */
export function findPath(nodes: TreeNode[], localId: number): string[] {
  for (const node of nodes) {
    if (node.localId === localId) return [node.key]
    if (node.ids.includes(localId)) return [node.key, ...findPath(node.children, localId)]
  }
  return []
}

export function filterTree(nodes: TreeNode[], query: string): TreeNode[] {
  const needle = query.trim().toLocaleLowerCase()
  if (!needle) return nodes
  return nodes.flatMap((node) => {
    if (node.label.toLocaleLowerCase().includes(needle)) return [node]
    const children = filterTree(node.children, needle)
    return children.length ? [{ ...node, children }] : []
  })
}

const attribute = (item: ItemData | undefined, name: string): string | null => {
  const field = item?.[name]
  if (!field || Array.isArray(field) || field.value === null || field.value === undefined) return null
  return formatValue(field.value)
}

const related = (item: ItemData | undefined, name: string): ItemData[] => {
  const field = item?.[name]
  return Array.isArray(field) ? field : []
}

function formatValue(value: unknown): string {
  if (typeof value === 'number' && !Number.isInteger(value)) return String(Number(value.toPrecision(10)))
  if (Array.isArray(value)) return value.map(formatValue).join(', ')
  return String(value)
}

const VALUE_KEYS = ['NominalValue', 'LengthValue', 'AreaValue', 'VolumeValue', 'CountValue', 'WeightValue',
  'TimeValue', 'EnumerationValues', 'ListValues']

function toPropertySet(set: ItemData, prefix = ''): PropertySet | null {
  const members = [...related(set, 'HasProperties'), ...related(set, 'Quantities')]
  if (members.length === 0) return null
  return {
    setName: prefix + (attribute(set, 'Name') ?? '—'),
    properties: members.map((member) => ({
      name: attribute(member, 'Name') ?? '—',
      value: VALUE_KEYS.map((key) => attribute(member, key)).find((value) => value !== null) ?? '',
    })),
  }
}

export type SectionLabels = { attributes: string; type: string; materials: string }

export function toElementDetails(
  item: ItemData,
  category: string | null,
  storeyName: string | null,
  labels: SectionLabels,
): ElementDetails {
  const properties = Object.entries(item)
    .filter(([key, field]) => !key.startsWith('_') && !Array.isArray(field) && field.value !== null && field.value !== undefined)
    .map(([name]) => ({ name, value: attribute(item, name) ?? '' }))
  const guid = attribute(item, '_guid')
  if (guid) properties.unshift({ name: 'GlobalId', value: guid })

  const sets: (PropertySet | null)[] = [{ setName: labels.attributes, properties }]
  const isType = (set: ItemData) => /(TYPE|STYLE)$/.test(attribute(set, '_category') ?? '')
  const definitions = related(item, 'IsDefinedBy')
  const types = definitions.filter(isType)
  sets.push(...definitions.filter((set) => !isType(set)).map((set) => toPropertySet(set)))
  for (const type of types) {
    sets.push({ setName: labels.type, properties: [{ name: 'Name', value: attribute(type, 'Name') ?? '' }] })
    sets.push(...related(type, 'HasPropertySets').map((set) => toPropertySet(set, `${labels.type}: `)))
  }
  const own = related(item, 'HasAssociations').flatMap(materialNames)
  const materials = [...new Set(own.length ? own : types.flatMap((type) => related(type, 'HasAssociations').flatMap(materialNames)))]
  if (materials.length) {
    sets.push({ setName: labels.materials, properties: materials.map((value, i) => ({ name: String(i + 1), value })) })
  }
  return {
    name: attribute(item, 'Name') ?? '—',
    ifcType: prettyCategory(category),
    storeyName,
    propertySets: sets.filter((set) => set !== null && set.properties.length > 0) as PropertySet[],
  }
}

function materialNames(material: ItemData): string[] {
  const nested = ['ForLayerSet', 'ForProfileSet', 'MaterialLayers', 'MaterialProfiles', 'MaterialConstituents', 'Materials', 'Material']
    .flatMap((key) => related(material, key))
  if (nested.length) {
    const thickness = attribute(material, 'LayerThickness')
    return nested.flatMap(materialNames).map((name) => (thickness ? `${name} (${thickness})` : name))
  }
  const name = attribute(material, 'Name')
  return name && attribute(material, '_category')?.startsWith('IFCMATERIAL') ? [name] : []
}
