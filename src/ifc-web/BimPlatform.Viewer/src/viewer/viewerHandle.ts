export type ViewerProps = {
  localFile: Blob
  /** `null` when the click hit nothing. */
  onElementPicked?: (globalId: string | null) => void
  onItemPicked?: (localId: number | null) => void
  onLoaded?: (modelID: number, loaded: { fromCache: boolean }) => void
  onProgress?: (share: number) => void
  onError?: (error: unknown) => void
}

/** What pages may ask of the 3D viewer besides its toolbar. */
export type ViewerHandle = {
  /** `null` clears the selection. An element without geometry selects nothing. */
  selectByGlobalId: (globalId: string | null, zoom: boolean) => Promise<void>
}
