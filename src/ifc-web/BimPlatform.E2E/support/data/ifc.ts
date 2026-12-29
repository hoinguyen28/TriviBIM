import { randomBytes } from 'node:crypto'

export interface IfcProperty { name: string; type: string; value: string | number; }

export interface IfcItem {
  type: 'IFCWALL' | 'IFCDOOR' | 'IFCCOLUMN' | 'IFCSPACE'
  name: string
  tag?: string
  longName?: string
  storey?: number
  properties?: IfcProperty[]
  /** Millimetres. Without it the element has no geometry. */
  box?: { x: number; y: number; z: number; width: number; depth: number; height: number }
}

const alphabet = '0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz_$'
const globalId = () => '0' + [...randomBytes(21)].map((byte) => alphabet[byte % 64]).join('')

function text(value: string | undefined): string {
  if (value === undefined) return '$'
  const encoded = value.replaceAll('\\', '\\\\').replaceAll("'", "''")
    .replace(/[^\x20-\x7e]/gu, (letter) => {
      const code = letter.codePointAt(0)!
      const digits = code > 0xffff ? 8 : 4
      return `\\X${digits / 2}\\${code.toString(16).toUpperCase().padStart(digits, '0')}\\X0\\`
    })
  return `'${encoded}'`
}

const real = (value: number) => Number.isInteger(value) ? `${value}.` : String(value)

function file(data: string[], schema = 'IFC2X3'): Buffer {
  return Buffer.from([
    'ISO-10303-21;', 'HEADER;', `FILE_DESCRIPTION(('${randomBytes(12).toString('hex')}'),'2;1');`,
    "FILE_NAME('','2026-01-01T00:00:00',(''),(''),'','','');", `FILE_SCHEMA(('${schema}'));`, 'ENDSEC;',
    'DATA;', ...data, 'ENDSEC;', 'END-ISO-10303-21;', '',
  ].join('\n'), 'ascii')
}

/** A file with the given elements on the given storeys. The project measures lengths in metres in its properties. */
export function ifcFile(items: IfcItem[], storeys = ['Ground Floor']): Buffer {
  const data: string[] = []
  const add = (entity: string) => `#${data.push(`#${data.length + 1}=${entity};`)}`
  const placement = (x: number, y: number, z: number) =>
    add(`IFCLOCALPLACEMENT($,${add(`IFCAXIS2PLACEMENT3D(${add(`IFCCARTESIANPOINT((${real(x)},${real(y)},${real(z)}))`)},$,$)`)})`)

  const person = add("IFCPERSON($,'','tester',$,$,$,$,$)")
  const organization = add("IFCORGANIZATION($,'Test',$,$,$)")
  const owner = add(`IFCOWNERHISTORY(${add(`IFCPERSONANDORGANIZATION(${person},${organization},$)`)},${
    add(`IFCAPPLICATION(${organization},'1','Test','Test')`)},$,.NOCHANGE.,$,$,$,1798185076)`)
  const units = add(`IFCUNITASSIGNMENT((${[
    'IFCSIUNIT(*,.LENGTHUNIT.,$,.METRE.)', 'IFCSIUNIT(*,.AREAUNIT.,$,.SQUARE_METRE.)', 'IFCSIUNIT(*,.VOLUMEUNIT.,$,.CUBIC_METRE.)',
    'IFCSIUNIT(*,.PLANEANGLEUNIT.,$,.RADIAN.)'].map(add).join()}))`)
  const origin = add(`IFCAXIS2PLACEMENT3D(${add('IFCCARTESIANPOINT((0.,0.,0.))')},$,$)`)
  const context = add(`IFCGEOMETRICREPRESENTATIONCONTEXT($,'Model',3,1.E-05,${origin},$)`)
  const project = add(`IFCPROJECT('${globalId()}',${owner},'Test',$,$,$,$,(${context}),${units})`)
  const ground = placement(0, 0, 0)
  const site = add(`IFCSITE('${globalId()}',${owner},'Site',$,$,${ground},$,$,.ELEMENT.,$,$,$,$,$)`)
  const building = add(`IFCBUILDING('${globalId()}',${owner},'Building',$,$,${ground},$,$,.ELEMENT.,$,$,$)`)
  const levels = storeys.map((name, i) =>
    add(`IFCBUILDINGSTOREY('${globalId()}',${owner},${text(name)},$,$,${ground},$,$,.ELEMENT.,${real(i * 3)})`))
  for (const [whole, parts] of [[project, [site]], [site, [building]], [building, levels]] as const)
    add(`IFCRELAGGREGATES('${globalId()}',${owner},$,$,${whole},(${parts.join()}))`)

  const contained = levels.map(() => [] as string[])
  const rooms = levels.map(() => [] as string[])
  for (const item of items) {
    const { box } = item
    let shape = '$'
    if (box) {
      const centre = add(`IFCAXIS2PLACEMENT2D(${add('IFCCARTESIANPOINT((0.,0.))')},$)`)
      const profile = add(`IFCRECTANGLEPROFILEDEF(.AREA.,$,${centre},${real(box.width / 1000)},${real(box.depth / 1000)})`)
      const solid = add(`IFCEXTRUDEDAREASOLID(${profile},${origin},${add('IFCDIRECTION((0.,0.,1.))')},${real(box.height / 1000)})`)
      shape = add(`IFCPRODUCTDEFINITIONSHAPE($,$,(${add(`IFCSHAPEREPRESENTATION(${context},'Body','SweptSolid',(${solid}))`)}))`)
    }
    const at = placement((box?.x ?? 0) / 1000, (box?.y ?? 0) / 1000, (box?.z ?? 0) / 1000)
    const start = `'${globalId()}',${owner},${text(item.name)},$,$,${at},${shape}`
    const end = {
      IFCWALL: `,${text(item.tag)}`, IFCCOLUMN: `,${text(item.tag)}`, IFCDOOR: `,${text(item.tag)},$,$`,
      IFCSPACE: `,${text(item.longName)},.ELEMENT.,.INTERNAL.,$`,
    }[item.type]
    const element = add(`${item.type}(${start}${end})`)
    ;(item.type === 'IFCSPACE' ? rooms : contained)[item.storey ?? 0].push(element)
    if (item.properties?.length) {
      const values = item.properties.map(({ name, type, value }) =>
        add(`IFCPROPERTYSINGLEVALUE(${text(name)},$,${type}(${typeof value === 'number' ? real(value) : text(value)}),$)`))
      const set = add(`IFCPROPERTYSET('${globalId()}',${owner},'Pset_Test',$,(${values.join()}))`)
      add(`IFCRELDEFINESBYPROPERTIES('${globalId()}',${owner},$,$,(${element}),${set})`)
    }
  }
  levels.forEach((level, i) => {
    if (contained[i].length)
      add(`IFCRELCONTAINEDINSPATIALSTRUCTURE('${globalId()}',${owner},$,$,(${contained[i].join()}),${level})`)
    if (rooms[i].length)
      add(`IFCRELAGGREGATES('${globalId()}',${owner},$,$,${level},(${rooms[i].join()}))`)
  })
  return file(data)
}

const wholeBox = { x: 0, y: 0, z: 0, width: 4000, depth: 4000, height: 4000 }

/** One big box, so that a click in the middle of the picture hits it. */
export const oneBox = (name: string, properties: IfcProperty[] = []) =>
  ifcFile([{ type: 'IFCWALL', name, tag: 'T-1', properties, box: wholeBox }])

export const smallIfc = () => oneBox('Wall')

/** Accepted by the upload, but no reader knows this schema, so the version becomes Failed. */
export const unreadableIfc = () => file([], 'IFC9')

/** White space after the end is allowed (A4.15), so the file keeps its content at any size. */
export function ifcOfSize(size: number): Buffer {
  const content = smallIfc()
  return Buffer.concat([content, Buffer.alloc(size - content.length, '\n')])
}
