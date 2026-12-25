import * as THREE from 'three'

type Line = { points: [THREE.Vector3, THREE.Vector3]; object: THREE.Line; label: HTMLDivElement }

export const formatLength = (metres: number) => `${Math.round(metres * 1000).toLocaleString('en-US').replace(/,/g, ' ')} mm`

const LABEL_STYLE = 'position:absolute;left:0;top:0;padding:2px 6px;border-radius:3px;background:#1d4ed8;color:#fff;'
  + 'font-size:12px;white-space:nowrap;pointer-events:none;will-change:transform'

export class LengthMeasure {
  private readonly lines: Line[] = []
  private readonly material = new THREE.LineBasicMaterial({ color: 0x60a5fa, depthTest: false })
  private draft: Line | null = null

  constructor(private readonly scene: THREE.Object3D, private readonly overlay: HTMLElement) {}

  get drafting() {
    return this.draft !== null
  }

  addPoint(point: THREE.Vector3) {
    if (!this.draft) {
      this.draft = this.newLine(point)
      return
    }
    this.setEnd(this.draft, point)
    this.lines.push(this.draft)
    this.draft = null
  }

  preview(point: THREE.Vector3) {
    if (this.draft) this.setEnd(this.draft, point)
  }

  cancel() {
    if (this.draft) this.remove(this.draft)
    this.draft = null
  }

  clear() {
    this.cancel()
    for (const line of this.lines.splice(0)) this.remove(line)
  }

  updateLabels(camera: THREE.Camera) {
    const { clientWidth, clientHeight } = this.overlay
    for (const { points, label } of this.draft ? [...this.lines, this.draft] : this.lines) {
      const middle = points[0].clone().lerp(points[1], 0.5).project(camera)
      label.hidden = middle.z > 1
      const x = ((middle.x + 1) / 2) * clientWidth
      const y = ((1 - middle.y) / 2) * clientHeight
      label.style.transform = `translate(${x}px, ${y}px) translate(-50%, -50%)`
    }
  }

  dispose() {
    this.clear()
    this.material.dispose()
  }

  private newLine(start: THREE.Vector3): Line {
    const points: Line['points'] = [start.clone(), start.clone()]
    const object = new THREE.Line(new THREE.BufferGeometry().setFromPoints(points), this.material)
    object.renderOrder = 10
    object.frustumCulled = false
    const label = document.createElement('div')
    label.style.cssText = LABEL_STYLE
    this.overlay.append(label)
    this.scene.add(object)
    const line = { points, object, label }
    this.setEnd(line, start)
    return line
  }

  private setEnd(line: Line, end: THREE.Vector3) {
    line.points[1].copy(end)
    line.object.geometry.setFromPoints(line.points)
    line.label.textContent = formatLength(line.points[0].distanceTo(end))
  }

  private remove(line: Line) {
    line.object.removeFromParent()
    line.object.geometry.dispose()
    line.label.remove()
  }
}
