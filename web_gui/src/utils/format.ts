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