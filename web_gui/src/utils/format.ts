const pad = (n: number, length = 2) => String(n).padStart(length, '0');

export function formatDateTime(value: string | number | Date): string {
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return '—';
    return (
        `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ` +
        `${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`
    );
}