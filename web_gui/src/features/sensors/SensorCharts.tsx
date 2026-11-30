import type { ReactElement } from 'react';
import { Center, Text } from '@mantine/core';
import {
    Area,
    AreaChart,
    CartesianGrid,
    Line,
    LineChart,
    ResponsiveContainer,
    Tooltip,
    XAxis,
    YAxis,
} from 'recharts';
import { formatChartTick, formatDateTime, formatNumber } from '../../utils/format';
import type { RawPoint, SensorSeries } from './readings';

const CHART_HEIGHT = 220;
const LINE_COLOR = '#2186df';
const BAND_COLOR = '#a0d4fd';
const GRID_COLOR = '#e8e9f3';
const TICK = { fontSize: 12, fill: '#888f98' };

export function ChartEmpty({ message = 'No readings in this period' }: { message?: string }) {
    return (
        <Center
            h={CHART_HEIGHT}
            bg="white"
            style={{ border: '1px dashed var(--mantine-color-gray-4)', borderRadius: 8 }}
        >
            <Text c="dimmed" size="sm">
                {message}
            </Text>
        </Center>
    );
}

const withUnit = (n: number, unit: string) => (unit ? `${formatNumber(n)} ${unit}` : formatNumber(n));

function ChartFrame({ children }: { children: ReactElement }) {
    return (
        <div style={{ background: 'white', borderRadius: 8, border: '1px solid var(--mantine-color-gray-3)', padding: '8px 8px 0 0' }}>
            <ResponsiveContainer width="100%" height={CHART_HEIGHT}>
                {children}
            </ResponsiveContainer>
        </div>
    );
}

export function NumericChart({ series, unit, label }: {
    series: SensorSeries;
    unit: string;
    label: string;
}) {
    const rangeMs = series.to - series.from;
    const xTickFormatter = (v: number) => formatChartTick(v, rangeMs);
    const yTickFormatter = (v: number) => formatNumber(v, 1);

    const data = series.points.filter((p): p is RawPoint & { value: number } => typeof p.value === 'number');
    if (data.length === 0) return <ChartEmpty />;
    return (
        <ChartFrame>
            <LineChart data={data}>
                <CartesianGrid stroke={GRID_COLOR} vertical={false} />
                <XAxis
                    dataKey="t"
                    type="number"
                    scale="time"
                    domain={[series.from, series.to]}
                    tickFormatter={xTickFormatter}
                    tick={TICK}
                    minTickGap={40}
                />
                <YAxis domain={['auto', 'auto']} tickFormatter={yTickFormatter} tick={TICK} width={56} unit={unit ? ` ${unit}` : undefined} />
                <Tooltip
                    labelFormatter={(t) => formatDateTime(Number(t))}
                    formatter={(value) => [withUnit(Number(value), unit), label]}
                />
                <Line
                    dataKey="value"
                    type="monotone"
                    stroke={LINE_COLOR}
                    strokeWidth={2}
                    dot={data.length < 60}
                    isAnimationActive={false}
                />
            </LineChart>
        </ChartFrame>
    );
}

export function BooleanChart({ series, label }: { series: SensorSeries; label: string }) {
    const data = series.points
        .filter((p) => typeof p.value === 'boolean')
        .map((p) => ({ t: p.t, v: p.value ? 1 : 0 }));
    if (data.length === 0) return <ChartEmpty />;

    const last = data[data.length - 1];
    const end = Math.min(series.to, Date.now());
    if (last.t < end) data.push({ t: end, v: last.v });

    const rangeMs = series.to - series.from;
    const fmt = (v: number) => (v === 1 ? 'true' : 'false');

    return (
        <ChartFrame>
            <AreaChart data={data}>
                <CartesianGrid stroke={GRID_COLOR} vertical={false} />
                <XAxis
                    dataKey="t"
                    type="number"
                    scale="time"
                    domain={[series.from, series.to]}
                    tickFormatter={(v: number) => formatChartTick(v, rangeMs)}
                    tick={TICK}
                    minTickGap={40}
                />
                <YAxis domain={[0, 1]} ticks={[0, 1]} tickFormatter={fmt} tick={TICK} width={56} />
                <Tooltip labelFormatter={(t) => formatDateTime(Number(t))} formatter={(value) => [fmt(Number(value)), label]} />
                <Area
                    dataKey="v"
                    type="stepAfter"
                    stroke={LINE_COLOR}
                    strokeWidth={2}
                    fill={BAND_COLOR}
                    fillOpacity={0.4}
                    isAnimationActive={false}
                />
            </AreaChart>
        </ChartFrame>
    );
}
