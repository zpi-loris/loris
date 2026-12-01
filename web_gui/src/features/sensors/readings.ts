import type { SensorReadingResponse, SensorResponse, SensorValueType } from '../../api/types.ts';
import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { queryKeys } from '../../api/queryKeys.ts';
import { REFETCH_INTERVAL_MS } from "../../config.ts";
import { getRangeMs, type TimeRangeKey } from './timeRange.ts';
import { getSensorReadings } from '../../api/endpoints.ts';
import { toNumber } from '../../utils/format.ts';

export interface RawPoint {
    t: number;
    value: number | boolean | string;
}

export interface SensorSeries {
    from: number;
    to: number;
    points: RawPoint[]
    latest: RawPoint | null;
}

export type SensorKind = 'numeric' | 'boolean' | 'text';

export function getSensorKind(valueType: SensorValueType): SensorKind {
    switch (valueType) {
        case 'int':
        case 'float':
            return 'numeric';
        case 'bool':
            return 'boolean';
        case 'text':
        default:
            return 'text';
    }
}

export function parseReadingValue(value: unknown, valueType: SensorValueType): RawPoint['value'] | null {
    if (value === null || value === undefined) return null;
    switch (valueType) {
        case 'int':
        case 'float':
            return toNumber(value);
        case 'bool':
            return value === true || value === 'true' || value === 1 || value === '1';
        case 'text':
            return String(value);
        default: {
            if (typeof value === 'boolean' || typeof value === 'number') return value;
            return toNumber(value) ?? String(value);
        }
    }
}

function toRawPoints(rows: SensorReadingResponse[], valueType: SensorValueType): RawPoint[] {
    const points: RawPoint[] = [];
    for (const row of rows) {
        const t = row.time ? Date.parse(row.time) : NaN;
        const value = parseReadingValue(row.value, valueType);
        if (!Number.isNaN(t) && value !== null) points.push({ t, value });
    }
    return points.sort((a, b) => a.t - b.t);
}

async function fetchSeries(sensor: SensorResponse, rangeMs: number, signal: AbortSignal): Promise<SensorSeries> {
    const to = Date.now();
    const from = to - rangeMs;

        const rows = await getSensorReadings(sensor.sensorId, new Date(from), new Date(to), signal);
        const points = toRawPoints(rows, sensor.valueType);
        return { from, to, points, latest: points.at(-1) ?? null };
}

export function useSensorReadings(sensor: SensorResponse, range: TimeRangeKey, enabled = true) {
    const rangeMs = getRangeMs(range);

    return useQuery({
        queryKey: queryKeys.readings(sensor.sensorId, range),
        queryFn: ({ signal }) => fetchSeries(sensor, rangeMs, signal),
        enabled,
        refetchInterval: enabled ? REFETCH_INTERVAL_MS : false,
        placeholderData: keepPreviousData,
    });
}