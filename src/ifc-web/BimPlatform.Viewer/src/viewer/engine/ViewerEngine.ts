import * as OBC from '@thatopen/components'
import { RenderedFaces, SnappingClass, type FragmentsModel, type MaterialDefinition } from '@thatopen/fragments'
import fragmentsWorkerUrl from '@thatopen/fragments/worker?url'
import * as THREE from 'three'
import { LengthMeasure } from './measure'
import { buildTree, toElementDetails, type ElementDetails, type SectionLabels, type TreeNode } from './modelData'

const MODEL_ID = 'model'
const PLAN_CUT_HEIGHT = 1.2
const CLICK_TOLERANCE = 4
const DOUBLE_CLICK_MS = 220

const WITH_RELATIONS = { attributes: true, relations: true }
const ONLY_ATTRIBUTES = { attributes: true, relations: false }
const NOTHING = { attributes: false, relations: false }

// The inverse relations list every element sharing a type or material, so they must stay off.
const PROPERTY_RELATIONS = {
  IsDefinedBy: WITH_RELATIONS, HasPropertySets: WITH_RELATIONS,
  HasProperties: ONLY_ATTRIBUTES, Quantities: ONLY_ATTRIBUTES,
  HasAssociations: WITH_RELATIONS, ForLayerSet: WITH_RELATIONS, MaterialLayers: WITH_RELATIONS,
  ForProfileSet: WITH_RELATIONS, MaterialProfiles: WITH_RELATIONS, MaterialConstituents: WITH_RELATIONS,
  Materials: ONLY_ATTRIBUTES, Material: ONLY_ATTRIBUTES,
  ObjectTypeOf: NOTHING, DefinesOccurrence: NOTHING, AssociatedTo: NOTHING,
}

const SELECTION: MaterialDefinition = {
  color: new THREE.Color(0x3b82f6), opacity: 1, transparent: false, renderedFaces: RenderedFaces.TWO,
}

export type EngineEvents = { onPick: (localId: number | null) => void }
export type Plan = { key: string; name: string }

export class ViewerEngine {
  private readonly components = new OBC.Components()
  private readonly world
  private readonly fragments
  private readonly clipper
  private readonly views
  private readonly measure
  private readonly listeners = new AbortController()

  private model: FragmentsModel | null = null
  private selection: number[] = []
  private selections = 0
  private hidden = new Set<number>()
  private isolated: number[] | null = null
  private sun: THREE.DirectionalLight | null = null
  private ground: THREE.Mesh | null = null
  private clicks: ReturnType<typeof setTimeout> | null = null
  private previewing = false
  private disposed = false

  clipping = false
  measuring = false

  constructor(container: HTMLElement, private readonly events: EngineEvents) {
    this.world = this.components.get(OBC.Worlds)
      .create<OBC.SimpleScene, OBC.OrthoPerspectiveCamera, OBC.SimpleRenderer>()
    const { world, components } = this
    world.scene = new OBC.SimpleScene(components)
    world.scene.setup()
    world.scene.three.background = new THREE.Color(0x1a1a1a)
    world.renderer = new OBC.SimpleRenderer(components, container)
    world.renderer.showLogo = false
    world.renderer.three.localClippingEnabled = true
    world.camera = new OBC.OrthoPerspectiveCamera(components)
    components.init()

    this.fragments = components.get(OBC.FragmentsManager)
    this.fragments.init(fragmentsWorkerUrl)
    world.camera.controls.addEventListener('update', () => void this.refresh())
    world.camera.projection.onChanged.add(() => this.model?.useCamera(world.camera.three))

    this.clipper = components.get(OBC.Clipper)
    this.clipper.material = new THREE.MeshBasicMaterial({
      color: 0x60a5fa, side: THREE.DoubleSide, transparent: true, opacity: 0.12, depthWrite: false,
    })
    this.clipper.onAfterDrag.add(() => void this.refresh(true))
    this.views = components.get(OBC.Views)
    this.views.world = world
    this.measure = new LengthMeasure(world.scene.three, container)
    world.renderer.onAfterUpdate.add(() => this.measure.updateLabels(world.camera.three))
    this.listen()
  }

  async load(data: Uint8Array): Promise<void> {
    const model = await this.fragments.core.load(data, { modelId: MODEL_ID, camera: this.world.camera.three })
    if (this.disposed) return
    this.model = model
    this.world.scene.three.add(model.object)
    await this.refresh(true)
    await this.fit()
  }

  async fit(ids?: number[]): Promise<void> {
    if (!this.model) return
    const box = ids?.length ? await this.model.getMergedBox(ids) : this.model.box
    if (box.isEmpty()) return
    await this.world.camera.controls.fitToBox(box, Boolean(ids?.length), {
      paddingTop: 0.5, paddingBottom: 0.5, paddingLeft: 0.5, paddingRight: 0.5,
    })
    await this.refresh(true)
  }

  // Selection and visibility

  async select(ids: number[]): Promise<void> {
    await this.whileOpen(() => this.highlight(ids))
  }

  private async highlight(ids: number[]): Promise<void> {
    if (!this.model || this.disposed) return
    const turn = ++this.selections
    await this.model.resetHighlight()
    // A later selection has started in the meantime.
    if (turn !== this.selections || this.disposed) return
    this.selection = ids
    if (ids.length) await this.model.highlight(ids, SELECTION)
    await this.refresh(true)
  }

  /** Elements without geometry, such as many rooms, select nothing. */
  async selectByGlobalId(globalId: string | null, zoom: boolean): Promise<void> {
    await this.whileOpen(() => this.find(globalId, zoom))
  }

  private async find(globalId: string | null, zoom: boolean): Promise<void> {
    if (!this.model || this.disposed) return
    const turn = ++this.selections
    const [localId] = globalId === null ? [null] : await this.model.getLocalIdsByGuids([globalId])
    if (turn !== this.selections || this.disposed) return
    const ids = localId === null || localId === undefined ? [] : [localId]
    await this.highlight(ids)
    if (zoom && !this.disposed && ids.length) await this.fit(ids)
  }

  async hideSelected(): Promise<void> {
    for (const id of this.selection) this.hidden.add(id)
    await this.select([])
    await this.applyVisibility()
  }

  async isolateSelected(): Promise<boolean> {
    if (!this.selection.length) return false
    this.isolated = [...this.selection]
    await this.applyVisibility()
    return true
  }

  async exitIsolate(): Promise<void> {
    this.isolated = null
    await this.applyVisibility()
  }

  async showAll(): Promise<void> {
    this.hidden.clear()
    this.isolated = null
    await this.applyVisibility()
  }

  private async applyVisibility() {
    if (!this.model) return
    await this.model.setVisible(undefined, this.isolated === null)
    if (this.isolated) await this.model.setVisible(this.isolated, true)
    if (this.hidden.size) await this.model.setVisible([...this.hidden], false)
    await this.refresh(true)
  }

  // Sections and measuring

  setClipping(active: boolean) {
    this.clipping = active
    this.clipper.visible = active
  }

  deletePlanes() {
    this.clipper.deleteAll()
    void this.refresh(true)
  }

  setMeasuring(active: boolean) {
    this.measuring = active
    if (!active) this.measure.cancel()
  }

  deleteMeasurements() {
    this.measure.clear()
  }

  // Floor plans

  async computePlans(): Promise<Plan[]> {
    if (!this.model) return []
    const ids = Object.values(await this.model.getItemsOfCategories([/^IFCBUILDINGSTOREY$/])).flat()
    const storeys = await this.model.getItemsData(ids, {
      attributesDefault: false, attributes: ['Name', 'Elevation'], relationsDefault: NOTHING,
    })
    const [, baseHeight] = await this.model.getCoordinates()
    const read = (field: unknown) => (field as { value?: unknown } | undefined)?.value
    return storeys
      .map((storey, i) => ({ key: String(ids[i]), name: String(read(storey.Name) ?? `#${ids[i]}`), elevation: Number(read(storey.Elevation) ?? 0) }))
      .sort((a, b) => a.elevation - b.elevation)
      .map(({ key, name, elevation }) => {
        if (!this.views.list.has(key)) {
          const point = new THREE.Vector3(0, elevation + baseHeight + PLAN_CUT_HEIGHT, 0)
          this.views.create(new THREE.Vector3(0, -1, 0), point, { id: key, world: this.world })
        }
        return { key, name }
      })
  }

  async openPlan(key: string): Promise<void> {
    if (!this.model) return
    this.views.open(key)
    this.model.useCamera(this.world.camera.three)
    await this.fit()
  }

  async closePlan(): Promise<void> {
    this.views.close()
    this.model?.useCamera(this.world.camera.three)
    await this.refresh(true)
  }

  // Shadow

  setShadow(active: boolean) {
    if (!this.model) return
    const { three: renderer } = this.world.renderer!
    if (active && !this.sun) this.createShadow(this.model.box)
    for (const object of [this.sun, this.sun?.target, this.ground]) if (object) object.visible = active
    renderer.shadowMap.enabled = active
    renderer.shadowMap.type = THREE.PCFShadowMap
    this.model.object.traverse((child) => {
      child.castShadow = active
      child.receiveShadow = active
    })
    this.world.scene.three.traverse((child) => {
      const material = (child as THREE.Mesh).material
      for (const m of Array.isArray(material) ? material : [material]) if (m) m.needsUpdate = true
    })
  }

  private createShadow(box: THREE.Box3) {
    const { center, radius } = box.getBoundingSphere(new THREE.Sphere())
    const sun = new THREE.DirectionalLight(0xffffff, 1.5)
    sun.position.copy(center).add(new THREE.Vector3(0.6, 1.2, 0.4).normalize().multiplyScalar(radius * 2))
    sun.target.position.copy(center)
    sun.castShadow = true
    sun.shadow.mapSize.set(4096, 4096)
    sun.shadow.normalBias = 0.05
    Object.assign(sun.shadow.camera, { left: -radius, right: radius, top: radius, bottom: -radius, near: radius * 0.5, far: radius * 4 })
    const ground = new THREE.Mesh(new THREE.PlaneGeometry(radius * 6, radius * 6), new THREE.ShadowMaterial({ opacity: 0.45 }))
    ground.rotation.x = -Math.PI / 2
    ground.position.set(center.x, box.min.y - 0.02, center.z)
    ground.receiveShadow = true
    this.world.scene.three.add(sun, sun.target, ground)
    this.sun = sun
    this.ground = ground
  }

  // Model data

  async getTree(): Promise<TreeNode[]> {
    if (!this.model) return []
    const root = await this.model.getSpatialStructure()
    const ids: number[] = []
    const collect = (item: typeof root) => {
      if (item.localId !== null) ids.push(item.localId)
      item.children?.forEach(collect)
    }
    collect(root)
    const data = await this.model.getItemsData(ids, {
      attributesDefault: false, attributes: ['Name', 'LongName'], relationsDefault: NOTHING,
    })
    const names = new Map<number, string>()
    data.forEach((item, i) => {
      const [name, longName] = [item.Name, item.LongName].map((f) => (f as { value?: unknown } | undefined)?.value)
      const text = [name, longName !== name && longName].filter(Boolean).join(' - ')
      if (text) names.set(ids[i], text)
    })
    return buildTree(root, names)
  }

  async getDetails(localId: number, storeyName: string | null, labels: SectionLabels): Promise<ElementDetails | null> {
    if (!this.model) return null
    const [item] = await this.model.getItemsData([localId], {
      attributesDefault: true, relationsDefault: NOTHING, relations: PROPERTY_RELATIONS,
    })
    if (!item) return null
    const category = (item._category as { value?: string } | undefined)?.value ?? null
    return toElementDetails(item, category, storeyName, labels)
  }

  async getGuid(localId: number): Promise<string | null> {
    return (await this.model?.getGuidsByLocalIds([localId]))?.[0] ?? null
  }

  dispose() {
    this.disposed = true
    this.listeners.abort()
    if (this.clicks) clearTimeout(this.clicks)
    this.measure.dispose()
    this.components.dispose()
  }

  /** Closing the viewer makes the engine refuse what is still under way. Nobody waits for that any more. */
  private async whileOpen(work: () => Promise<void>): Promise<void> {
    try {
      await work()
    } catch (error) {
      if (!this.disposed) throw error
    }
  }

  // Input

  private async refresh(force = false) {
    if (!this.disposed) await this.fragments.core.update(force)
  }

  private listen() {
    const { signal } = this.listeners
    const canvas = this.world.renderer!.three.domElement
    let down = { x: 0, y: 0 }
    const run = (action: Promise<void>) => action.catch((error) => {
      if (!this.disposed) console.error('[ViewerEngine]', error)
    })
    canvas.addEventListener('pointerdown', (e) => { down = { x: e.clientX, y: e.clientY } }, { signal, capture: true })
    canvas.addEventListener('click', (e) => {
      if (Math.hypot(e.clientX - down.x, e.clientY - down.y) > CLICK_TOLERANCE) return
      const mouse = new THREE.Vector2(e.clientX, e.clientY)
      if (this.measuring || !this.clipping) {
        void run(this.click(mouse))
        return
      }
      // With sections on, a double click places a plane and must not also change the selection.
      if (this.clicks) return
      this.clicks = setTimeout(() => {
        this.clicks = null
        void run(this.click(mouse))
      }, DOUBLE_CLICK_MS)
    }, { signal })
    canvas.addEventListener('dblclick', () => {
      if (!this.clipping || this.measuring) return
      if (this.clicks) clearTimeout(this.clicks)
      this.clicks = null
      void run(this.clipper.create(this.world).then(() => this.refresh(true)))
    }, { signal })
    canvas.addEventListener('pointermove', (e) => {
      if (!this.measure.drafting || this.previewing) return
      this.previewing = true
      void run(this.raycast(new THREE.Vector2(e.clientX, e.clientY), true)
        .then((hit) => { if (hit) this.measure.preview(hit.point) })
        .finally(() => { this.previewing = false }))
    }, { signal })
    window.addEventListener('keydown', (e) => { if (e.key === 'Escape') this.measure.cancel() }, { signal })
  }

  private async click(mouse: THREE.Vector2) {
    const hit = await this.raycast(mouse, this.measuring)
    if (this.disposed) return
    if (this.measuring) {
      if (hit) this.measure.addPoint(hit.point)
      return
    }
    await this.select(hit ? [hit.localId] : [])
    this.events.onPick(hit?.localId ?? null)
  }

  private async raycast(mouse: THREE.Vector2, snap: boolean) {
    const data = { camera: this.world.camera.three, mouse, dom: this.world.renderer!.three.domElement }
    if (snap) {
      const snapped = await this.fragments.raycast({ ...data, snappingClasses: [SnappingClass.POINT, SnappingClass.LINE] })
      if (snapped) return snapped
    }
    return this.fragments.raycast(data)
  }
}
