import { Alert, Group, Paper, Skeleton, Stack, Text } from '@mantine/core';
import type { SensorResponse } from '../../api/types';
import type { ReactNode } from 'react';
import { formatDateTime, formatNumber } from '../../utils/format';
import { getSensorKind, type RawPoint, useSensorReadings } from './readings';
import type { TimeRangeKey } from './timeRange.ts';
import { BooleanChart, NumericChart } from './SensorCharts.tsx';
import { getErrorMessage } from '../../utils/errors.ts';
import { TextHistory } from './TextHistory.tsx';

function formatLatest(value: RawPoint['value'], unit?: string): string {
    if (typeof value === 'number') return unit ? `${formatNumber(value)} ${unit}` : formatNumber(value);
    if (typeof value === 'boolean') return value ? 'true' : 'false';
    return value;
}

export function SensorPanel({ sensor, range, enabled = true, titlePrefix, actions, size = 'md' }: {
    sensor: SensorResponse;
    range: TimeRangeKey;
    enabled?: boolean;
    titlePrefix?: ReactNode;
    actions?: ReactNode;
    size?: 'md' | 'lg';
}) {
    const query = useSensorReadings(sensor, range, enabled);
    const series = query.data;
    const kind = getSensorKind(sensor.valueType)
    const latest = series?.latest ?? null;
    const fz = size === 'lg' ? 'xl' : 'md';

    let body: ReactNode;
    if (query.isPending) {
        body = <Skeleton h={220} radius="md" />;
    } else if (!series) {
        body = (
            <Alert color="red" variant="light">
                Could not load readings: {getErrorMessage(query.error)}
            </Alert>
        );
    } else if (kind === 'numeric') {
        body = <NumericChart series={series} unit={sensor.unit ?? ''} label={sensor.name} />;
    } else if (kind === 'boolean') {
        body = <BooleanChart series={series} label={sensor.name} />;
    } else {
        body = <TextHistory points={series.points} />
    }

    return (
        <Paper withBorder p="md" bg="gray.0">
            <Stack gap="sm">
                <Group justify="space-between" align="flex-start" wrap="nowrap">
                    <Stack gap={2}>
                        <Group gap={6} align="baseline" wrap="wrap">
                            <Text fw={700} fz={fz}>
                                {titlePrefix}
                                {sensor.name}
                            </Text>
                            <Text fz={fz}>:</Text>
                            <Text fw={700} fz={fz} c="blue.7">
                                {latest ? formatLatest(latest.value, sensor.unit) : '—'}
                            </Text>
                            <Text fz={fz} c="dimmed">
                                ({sensor.valueType})
                            </Text>
                        </Group>
                        {sensor.description && (
                            <Text fz={fz} c="dimmed">
                                {sensor.description}
                            </Text>
                        )}
                        <Text size="xs" c="dimmed">
                            {latest ? `Last reading ${formatDateTime(latest.t)}` : 'No recent readings'}
                            {query.isError && series && ' · refresh failed, showing cached data'}
                        </Text>
                    </Stack>
                    {actions && (
                        <Group gap="xs" wrap="nowrap">
                            {actions}
                        </Group>
                    )}
                </Group>
            {body}
            </Stack>
        </Paper>
    );
}
