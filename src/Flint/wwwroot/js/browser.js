// What only the browser knows: the time zone its user reads times in
export function timeZone() {
    return Intl.DateTimeFormat().resolvedOptions().timeZone;
}
