/** A value from the address bar as one part of a request path. Browsers resolve dots, also encoded ones, to another path. */
export const pathSegment = (value: string) => encodeURIComponent(/^\.+$/.test(value) ? '-' : value)
