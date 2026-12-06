const pad = (n: number, length = 2) => String(n).padStart(length, '0');

export function formatDateTime(value: string | number | Date): string {
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return '—';
    return (
        `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ` +
        `${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`
    );
}

export function formatMinutesAgo(minutes: number): string {
    if (minutes < 1) return 'just now';
    if (minutes < 60) return `${minutes} min ago`;
    const hours = Math.floor(minutes / 60);
    if (hours < 24) return `${hours} h ${minutes % 60} min ago`;
    const days = Math.floor(hours / 24);
    return `${days} d ${hours % 24} h ago`;
}

export function formatDevEui(devEui: string): string {
    return devEui.toUpperCase().match(/.{1,2}/g)?.join(':') ?? devEui;
}

export function formatChartTick(ms: number, rangeMs: number): string {
    const d = new Date(ms);
    const time = `${pad(d.getHours())}:${pad(d.getMinutes())}`;
    return rangeMs > 24 * 3600_000 ? `${pad(d.getDate())}.${pad(d.getMonth() + 1)} ${time}` : time;
}

export function toNumber(value: unknown): number | null {
    if (typeof value === 'number') return Number.isFinite(value) ? value : null;
    if (typeof value === 'string' && value.trim() !== '') {
        const n = Number(value);
        return Number.isFinite(n) ? n : null;
    }
    return null;
}

export function formatNumber(n: number, maximumFractionDigits = 5): string {
    return n.toLocaleString(undefined, { maximumFractionDigits });
}

export function stringifyValue(value: unknown): string {
    if (value === null || value === undefined) return '—';
    if (typeof value === 'string') return value;
    return JSON.stringify(value);
}
