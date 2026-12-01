import { useCallback, useState } from 'react';

const HOUR = 3600000;

export const TIME_RANGES = [
    { value: '1h', label: '1 h', ms: HOUR },
    { value: '4h', label: '4 h', ms: 4 * HOUR },
    { value: '12h', label: '12 h', ms: 12 * HOUR },
    { value: '24h', label: '24 h', ms: 24 * HOUR },
    { value: '3d', label: '3 d', ms: 72 * HOUR },
    { value: '7d', label: '7 d', ms: 168 * HOUR },
] as const;

export type TimeRangeKey = (typeof TIME_RANGES)[number]['value'];

export const DEFAULT_TIME_RANGE: TimeRangeKey = '4h';

export const isTimeRangeKey = (value: unknown): value is TimeRangeKey =>
    TIME_RANGES.some((r) => r.value === value);

export const getRangeMs = (key: TimeRangeKey): number =>
    TIME_RANGES.find((r) => r.value === key)?.ms ?? 4 * HOUR;

export function useTimeRange(storageKey: string) {
    const [range, setRangeState] = useState<TimeRangeKey>(() => {
        const stored = window.localStorage.getItem(storageKey);
        return isTimeRangeKey(stored) ? stored : DEFAULT_TIME_RANGE;
    });
    const setRange = useCallback(
        (value: TimeRangeKey) => {
            setRangeState(value);
            window.localStorage.setItem(storageKey, value);
        },
        [storageKey],
    );
    return [range, setRange] as const;
}