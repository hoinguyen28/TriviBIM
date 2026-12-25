import { useSyncExternalStore } from 'react'

const vi = {
  title: 'Xem file IFC',
  dropHere: 'Bấm để chọn hoặc kéo thả file IFC vào đây',
  dropNote: 'IFC2x3 và IFC4. File được xử lý trên máy của bạn, không tải lên đâu.',
  notIfc: 'File này không phải file IFC.',
  back: 'Quay lại',
  openAnother: 'Mở file khác',
  loading: 'Đang mở',
  cancel: 'Hủy',
  loaded: 'Đã mở xong',
  loadedFromCache: 'Đã mở từ bản lưu trong trình duyệt',
  loadError: 'Không đọc được file',
  clearCache: 'Xóa các model đã lưu trong trình duyệt',
  cacheCleared: 'Đã xóa',
  tree: 'Cây model',
  search: 'Tìm theo tên',
  noResults: 'Không tìm thấy',
  properties: 'Thuộc tính',
  pickHint: 'Chọn một phần tử để xem thuộc tính.',
  selectedCount: 'phần tử đang chọn',
  sectionAttributes: 'Thông tin chung',
  sectionType: 'Loại',
  sectionMaterials: 'Vật liệu',
  sectionOn: 'Bật mặt cắt: bấm đúp lên bề mặt để cắt, kéo mũi tên để di chuyển',
  sectionOff: 'Tắt chế độ mặt cắt',
  sectionClear: 'Xóa tất cả mặt cắt',
  measureOn: 'Đo khoảng cách: bấm 2 điểm, Esc để hủy',
  measureOff: 'Tắt đo khoảng cách',
  measureClear: 'Xóa tất cả kích thước',
  hide: 'Ẩn phần tử đang chọn',
  showAll: 'Hiện tất cả',
  isolate: 'Chỉ hiện phần tử đang chọn',
  isolateExit: 'Thoát chế độ chỉ hiện phần tử đang chọn',
  shadowOn: 'Bật bóng đổ',
  shadowOff: 'Tắt bóng đổ',
  plansCompute: 'Tạo mặt bằng theo tầng',
  plansComputing: 'Đang tạo mặt bằng...',
  plansPick: 'Chọn tầng',
  plansExit: 'Quay lại 3D',
}

const en: Record<keyof typeof vi, string> = {
  title: 'IFC viewer',
  dropHere: 'Click to choose an IFC file, or drop it here',
  dropNote: 'IFC2x3 and IFC4. The file is processed on your computer and is not uploaded.',
  notIfc: 'This is not an IFC file.',
  back: 'Back',
  openAnother: 'Open another file',
  loading: 'Opening',
  cancel: 'Cancel',
  loaded: 'Opened',
  loadedFromCache: 'Opened from the copy saved in this browser',
  loadError: 'The file could not be read',
  clearCache: 'Delete the models saved in this browser',
  cacheCleared: 'Deleted',
  tree: 'Model tree',
  search: 'Search by name',
  noResults: 'Nothing found',
  properties: 'Properties',
  pickHint: 'Select an element to see its properties.',
  selectedCount: 'elements selected',
  sectionAttributes: 'General',
  sectionType: 'Type',
  sectionMaterials: 'Materials',
  sectionOn: 'Section: double-click a surface to cut, drag the arrow to move',
  sectionOff: 'Turn off sections',
  sectionClear: 'Delete all sections',
  measureOn: 'Measure distance: click 2 points, Esc to cancel',
  measureOff: 'Turn off measuring',
  measureClear: 'Delete all dimensions',
  hide: 'Hide the selected elements',
  showAll: 'Show all',
  isolate: 'Show only the selected elements',
  isolateExit: 'Leave isolation',
  shadowOn: 'Turn on shadows',
  shadowOff: 'Turn off shadows',
  plansCompute: 'Create storey plans',
  plansComputing: 'Creating plans...',
  plansPick: 'Choose a storey',
  plansExit: 'Back to 3D',
}

export const catalogs = { vi, en }
export type Lang = keyof typeof catalogs
export type TextKey = keyof typeof vi

const KEY = 'bim_lang'
const listeners = new Set<() => void>()
let current: Lang = initial()

function initial(): Lang {
  if (typeof localStorage === 'undefined') return 'vi'
  const saved = localStorage.getItem(KEY)
  if (saved === 'vi' || saved === 'en') return saved
  return navigator.language.startsWith('vi') ? 'vi' : 'en'
}

export function setLang(lang: Lang) {
  current = lang
  localStorage.setItem(KEY, lang)
  listeners.forEach((notify) => notify())
}

export function useI18n() {
  const lang = useSyncExternalStore(
    (notify) => { listeners.add(notify); return () => { listeners.delete(notify) } },
    () => current,
  )
  return { lang, t: (key: TextKey) => catalogs[lang][key] }
}
