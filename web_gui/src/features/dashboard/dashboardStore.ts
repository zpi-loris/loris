import { useCallback, useMemo, useSyncExternalStore } from 'react';
import { useCurrentUser } from '../../auth/useAuth';

export interface DashboardPin {
    deviceId: string;
    sensorId: string;
    deviceName?: string;
    sensorName?: string;
}

const CHANGE_EVENT = 'loris:dashboard-change';
const storageKey = (userId: string) => `loris.dashboard.${userId}`;

function parsePins(raw: string | null): DashboardPin[] {
    if (!raw) return [];
    try {
        const value: unknown = JSON.parse(raw);
        if (!Array.isArray(value)) return [];
        return value.filter(
            (p): p is DashboardPin =>
                typeof p === 'object' && p !== null && typeof p.deviceId === 'string' && typeof p.sensorId === 'string',
        );
    } catch {
        return [];
    }
}

function subscribe(onChange: () => void) {
    window.addEventListener(CHANGE_EVENT, onChange);
    window.addEventListener('storage', onChange);
    return () => {
        window.removeEventListener(CHANGE_EVENT, onChange);
        window.removeEventListener('storage', onChange);
    };
}

export function useDashboardPins() {
    const user = useCurrentUser();
    const key = storageKey(user.id);
    const raw = useSyncExternalStore(subscribe, () => window.localStorage.getItem(key));
    const pins = useMemo(() => parsePins(raw), [raw]);

    const write = useCallback(
        (next: DashboardPin[]) => {
            window.localStorage.setItem(key, JSON.stringify(next));
            window.dispatchEvent(new Event(CHANGE_EVENT));
        },
        [key],
    );

    const isPinned = useCallback((sensorId: string) => pins.some((p) => p.sensorId === sensorId), [pins]);

    const add = useCallback(
        (pin: DashboardPin) => {
            if (!pins.some((p) => p.sensorId === pin.sensorId)) write([...pins, pin]);
        },
        [pins, write],
    );

    const remove = useCallback(
        (sensorId: string) => write(pins.filter((p) => p.sensorId !== sensorId)),
        [pins, write],
    );

    const move = useCallback(
        (sensorId: string, direction: -1 | 1) => {
            const index = pins.findIndex((p) => p.sensorId === sensorId);
            const target = index + direction;
            if (index < 0 || target < 0 || target >= pins.length) return;
            const next = [...pins];
            [next[index], next[target]] = [next[target], next[index]];
            write(next);
        },
        [pins, write],
    );

    return { pins, isPinned, add, remove, move };
}
