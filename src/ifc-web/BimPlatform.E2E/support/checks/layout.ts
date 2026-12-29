import { expect, type Page } from '@playwright/test'

/** What does not fit: a page that scrolls sideways, covered controls and texts, and texts on top of each other. */
const layoutProblems = (page: Page) => page.evaluate(() => {
  const problems: string[] = []
  const root = document.scrollingElement!
  const describe = (element: Element) => `<${element.tagName.toLowerCase()}> "${(element.textContent || element.getAttribute('aria-label') || '').trim().slice(0, 40)}"`
  const movedSideways = () => {
    const moved = root.scrollLeft !== 0 || document.body.scrollLeft !== 0
    root.scrollLeft = document.body.scrollLeft = 0
    return moved
  }
  root.scrollLeft = document.body.scrollLeft = 10_000
  if (movedSideways()) problems.push('the page scrolls sideways')

  // Behind an open dialog everything may be covered.
  const scope = [...document.querySelectorAll('[role=dialog],[role=alertdialog],dialog[open]')].find((d) => d.checkVisibility()) ?? document.body
  const shown = (element: Element) => element.checkVisibility({ visibilityProperty: true, opacityProperty: true })

  /** The part of the rectangle that is not cut off by a surrounding area. */
  const clipped = (rect: DOMRect, element: Element | null) => {
    let { left, top, right, bottom } = rect
    for (let area = element; area && area !== document.body && area !== document.documentElement; area = area.parentElement) {
      const style = getComputedStyle(area)
      if (style.overflowX === 'visible' && style.clipPath === 'none' && style.clip === 'auto') continue
      const box = area.getBoundingClientRect()
      if (style.clip !== 'auto' || style.clipPath !== 'none') return null
      ;[left, top, right, bottom] = [Math.max(left, box.left), Math.max(top, box.top), Math.min(right, box.right), Math.min(bottom, box.bottom)]
    }
    return right - left > 4 && bottom - top > 4 ? { left, top, right, bottom } : null
  }

  const related = (a: Element, b: Element) => a.contains(b) || b.contains(a)
    || (b.closest('label')?.contains(a) ?? false) || (a.closest('label')?.contains(b) ?? false)
  const checkHit = (element: Element, rectOf: () => DOMRect | undefined) => {
    element.scrollIntoView({ block: 'center', inline: 'nearest' })
    if (movedSideways()) problems.push(`${describe(element)} is outside of the page`)
    const rect = rectOf()
    const visible = rect && clipped(rect, element)
    if (!visible || getComputedStyle(element).pointerEvents === 'none') return
    const [x, y] = [(visible.left + visible.right) / 2, (visible.top + visible.bottom) / 2]
    if (x < 0 || y < 0 || x > innerWidth || y > innerHeight) return
    const hit = document.elementFromPoint(x, y)
    if (hit && !related(element, hit)) problems.push(`${describe(element)} is covered by ${describe(hit)}`)
  }

  for (const control of scope.querySelectorAll('a[href],button,input,select,textarea'))
    if (shown(control)) checkHit(control, () => control.getBoundingClientRect())

  const texts: { node: Text; parent: Element }[] = []
  const walker = document.createTreeWalker(scope, NodeFilter.SHOW_TEXT)
  while (walker.nextNode()) {
    const node = walker.currentNode as Text
    const parent = node.parentElement!
    if (node.data.trim() && shown(parent) && !parent.closest('script,style,option,canvas,svg')) texts.push({ node, parent })
  }
  const rectsOf = (node: Text) => {
    const range = document.createRange()
    range.selectNodeContents(node)
    return [...range.getClientRects()]
  }
  for (const { node, parent } of texts) checkHit(parent, () => rectsOf(node)[0])

  root.scrollTop = 0
  const placed = texts.flatMap(({ node, parent }) => rectsOf(node).map((rect) => ({ parent, rect: clipped(rect, parent) })))
    .filter((item) => item.rect !== null)
  placed.forEach((a, i) => placed.slice(i + 1).forEach((b) => {
    if (related(a.parent, b.parent)) return
    const width = Math.min(a.rect!.right, b.rect!.right) - Math.max(a.rect!.left, b.rect!.left)
    const height = Math.min(a.rect!.bottom, b.rect!.bottom) - Math.max(a.rect!.top, b.rect!.top)
    if (width > 4 && height > 5) problems.push(`${describe(a.parent)} overlaps ${describe(b.parent)}`)
  }))
  return [...new Set(problems)]
})

export async function expectGoodLayout(page: Page): Promise<void> {
  await expect(async () => expect(await layoutProblems(page)).toEqual([])).toPass({ timeout: 8_000 })
}
