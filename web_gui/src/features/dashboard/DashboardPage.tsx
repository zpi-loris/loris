import { ActionIcon, Alert, Button, Group, Stack, Text, Tooltip } from '@mantine/core';
import { IconArrowDown, IconArrowUp, IconTrash } from '@tabler/icons-react';
import { Link } from 'react-router';
import { PageHeader } from '../../components/PageHeader';
import { EmptyState, QueryContent } from '../../components/QueryState';
import { TimeRangeControl } from '../../components/TimeRangeControl';
import { useDevices } from '../devices/hooks';
import { SensorPanel } from '../sensors/SensorPanel';
import { useTimeRange } from '../sensors/timeRange';
import { useDashboardPins, type DashboardPin } from './dashboardStore';

function PinActions({ pin, index, total, onMove, onRemove }: {
    pin: DashboardPin;
    index: number;
    total: number;
    onMove: (sensorId: string, direction: -1 | 1) => void;
    onRemove: (sensorId: string) => void;
}) {
    return (
        <>
            {total > 1 && (
                <>
                    <Tooltip label="Move up">
                        <ActionIcon variant="default" size="lg" disabled={index === 0} onClick={() => onMove(pin.sensorId, -1)}>
                            <IconArrowUp size={18} />
                        </ActionIcon>
                    </Tooltip>
                    <Tooltip label="Move down">
                        <ActionIcon
                            variant="default"
                            size="lg"
                            disabled={index === total - 1}
                            onClick={() => onMove(pin.sensorId, 1)}
                        >
                            <IconArrowDown size={18} />
                        </ActionIcon>
                    </Tooltip>
                </>
            )}
            <Tooltip label="Remove from dashboard">
                <ActionIcon variant="default" color="red" size="lg" c="red" onClick={() => onRemove(pin.sensorId)}>
                    <IconTrash size={18} />
                </ActionIcon>
            </Tooltip>
        </>
    );
}

export function DashboardPage() {
    const [range, setRange] = useTimeRange('loris.range.dashboard');
    const devicesQuery = useDevices(['active']);
    const { pins, remove, move } = useDashboardPins();

    return (
        <Stack gap="lg">
            <PageHeader
                title="Dashboard"
                description="Monitor sensors chosen from the Active Devices screen."
                actions={pins.length > 0 && <TimeRangeControl value={range} onChange={setRange} />}
            />

            {pins.length === 0 ? (
                <EmptyState
                    title="Your dashboard is empty"
                    description="Use “Active Devices” to add the sensors you want to monitor here."
                    action={
                        <Button component={Link} to="/devices/active" mt="sm">Go to Active Devices</Button>
                    }
                />
            ) : (
                <QueryContent query={devicesQuery}>
                    {(devices) => (
                        <Stack gap="lg">
                            {pins.map((pin, index) => {
                                const device = devices.find((d) => d.deviceId === pin.deviceId);
                                const sensor = device?.sensors?.find((s) => s.sensorId === pin.sensorId);
                                const actions = (
                                    <PinActions pin={pin} index={index} total={pins.length} onMove={move} onRemove={remove} />
                                );

                                if (!device || !sensor) {
                                    return (
                                        <Alert key={pin.sensorId} color="gray" variant="light" title="Sensor unavailable">
                                            <Group justify="space-between" wrap="nowrap">
                                                <Text size="sm">
                                                    {pin.deviceName ?? 'Unknown device'}: {pin.sensorName ?? 'unknown sensor'} - the device is not active anymore.
                                                </Text>
                                                <Group gap="xs" wrap="nowrap">
                                                    {actions}
                                                </Group>
                                            </Group>
                                        </Alert>
                                    );
                                }

                                return (
                                    <SensorPanel
                                        key={pin.sensorId}
                                        sensor={sensor}
                                        range={range}
                                        size="lg"
                                        titlePrefix={`${device.friendlyName} - `}
                                        actions={actions}
                                    />
                                );
                            })}
                        </Stack>
                    )}
                </QueryContent>
            )}
        </Stack>
    );
}
