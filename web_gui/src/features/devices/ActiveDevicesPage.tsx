import { useQueryClient } from '@tanstack/react-query';
import { useManualRefresh } from '../../utils/useManualRefresh';
import { useCallback } from 'react';
import { useDevices } from './hooks';
import { Button, Stack } from '@mantine/core';
import { IconRefresh } from '@tabler/icons-react';
import { Link } from 'react-router';
import { queryKeys } from '../../api/queryKeys';
import { EmptyState, QueryContent } from '../../components/QueryState';
import { PageHeader } from '../../components/PageHeader';
import { ActiveDeviceCard } from './ActiveDeviceCard.tsx';
import { useTimeRange } from '../sensors/timeRange.ts';
import { TimeRangeControl } from '../../components/TimeRangeControl.tsx';

export function ActiveDevicesPage() {
    const queryClient = useQueryClient();
    const query = useDevices(['active']);
    const [range, setRange] = useTimeRange('loris.range.active-devices');

    const refreshAll = useCallback(
        () =>
            Promise.all([
                query.refetch(),
                queryClient.refetchQueries({ queryKey: queryKeys.readingsRoot, type: 'active' }),
            ]),
        [query, queryClient],
    );
    const [refreshing, refresh] = useManualRefresh(refreshAll);

    return (
        <Stack gap="lg">
            <PageHeader
                title="Active Devices"
                description="Monitor sensor graphs and invoke actuator functions in real-time."
                actions={
                    <>
                        <TimeRangeControl value={range} onChange={setRange} />
                        <Button variant="default" leftSection={<IconRefresh size={18} />} loading={refreshing} onClick={refresh}>
                            Refresh All
                        </Button>
                    </>
                }
            />

            <QueryContent
                query={query}
                isEmpty={(devices) => devices.length === 0}
                empty={
                    <EmptyState
                        title="No active devices"
                        description="Accept a device on the Pending Devices screen to start collecting readings."
                        action={
                            <Button component={Link} to="/devices/pending" mt="sm">
                                Go to Pending Devices
                            </Button>
                        }
                    />
                }
            >
                {(devices) => (
                    <Stack gap="lg">
                        {devices.map((device) => (
                            <ActiveDeviceCard
                                key={device.deviceId}
                                device={device}
                                range={range}
                                defaultExpanded={devices.length === 1}
                            />
                        ))}
                    </Stack>
                )}
            </QueryContent>
        </Stack>
    );
}
