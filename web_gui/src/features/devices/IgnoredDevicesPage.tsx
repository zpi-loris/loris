import { Button, Stack } from '@mantine/core';
import { IconArrowBackUp, IconRefresh } from '@tabler/icons-react';
import { PageHeader } from '../../components/PageHeader';
import { EmptyState, QueryContent } from '../../components/QueryState';
import { useManualRefresh } from '../../utils/useManualRefresh';
import { DeviceListTabs } from './DeviceListTabs';
import { DeviceSummaryCard } from './DeviceSummaryCard';
import { useDevices, useIgnoreDevice } from './hooks';
import { AdminOnly } from '../../auth/guards.tsx';

export function IgnoredDevicesPage() {
    const query = useDevices(['ignored']);
    const ignore = useIgnoreDevice();
    const [refreshing, refresh] = useManualRefresh(query.refetch);

    return (
        <Stack gap="lg">
            <PageHeader
                title="Ignored Devices"
                description="Devices hidden from the application. Restore a device to review it again."
                actions={
                    <Button variant="default" leftSection={<IconRefresh size={18} />} loading={refreshing} onClick={refresh}>
                        Refresh
                    </Button>
                }
            />
            <DeviceListTabs />

            <QueryContent
                query={query}
                isEmpty={(devices) => devices.length === 0}
                empty={<EmptyState title="No ignored devices" description="Devices you ignore will be listed here." />}
            >
                {(devices) => (
                    <Stack gap="lg">
                        {devices.map((device) => (
                            <DeviceSummaryCard
                                key={device.deviceId}
                                device={device}
                                actions={
                                    <AdminOnly>
                                        <Button
                                            variant="default"
                                            leftSection={<IconArrowBackUp size={18}/>}
                                            loading={ignore.isPending && ignore.variables?.device.deviceId === device.deviceId}
                                            onClick={() => ignore.mutate({device, revert: true})}
                                        >
                                            Restore
                                        </Button>
                                    </AdminOnly>
                                }
                            />
                        ))}
                    </Stack>
                )}
            </QueryContent>
        </Stack>
    );
}
