import { useState } from 'react';
import { Button, Stack, Text } from '@mantine/core';
import { modals } from '@mantine/modals';
import { IconRadar } from '@tabler/icons-react';
import type { DeviceDetailsResponse } from '../../api/types';
import { PageHeader } from '../../components/PageHeader';
import { EmptyState, QueryContent } from '../../components/QueryState';
import { useManualRefresh } from '../../utils/useManualRefresh';
import { AcceptDeviceModal } from './AcceptDeviceModal';
import { DeviceSummaryCard } from './DeviceSummaryCard';
import { useDevices, useIgnoreDevice } from './hooks';
import { DeviceListTabs } from "./DeviceListTabs.tsx";
import { AdminOnly } from '../../auth/guards.tsx';

export function PendingDevicesPage() {
    const query = useDevices(['pending']);
    const ignore = useIgnoreDevice();
    const [accepting, setAccepting] = useState<DeviceDetailsResponse | null>(null);
    const [scanning, scan] = useManualRefresh(query.refetch);

    const confirmIgnore = (device: DeviceDetailsResponse) =>
        modals.openConfirmModal({
            title: `Ignore ${device.deviceName}?`,
            centered: true,
            children: (
                <Text size="sm">
                    The device will be hidden from the pending devices. It is not changed in any way and you can restore it from the <b>Ignored</b> tab.
                </Text>
            ),
            labels: { confirm: 'Ignore', cancel: 'Cancel' },
            confirmProps: { color: 'red' },
            onConfirm: () => ignore.mutate({ device, revert: false }),
        });

    return (
        <Stack gap="lg">
            <PageHeader
                title="Discovered Pending Devices"
                description="Review newly discovered devices ready for connection"
                actions={
                    <Button variant="default" leftSection={<IconRadar size={18} />} loading={scanning} onClick={scan}>
                        Scan for Devices
                    </Button>
                }
            />
            <DeviceListTabs />

            <QueryContent
                query={query}
                isEmpty={(devices) => devices.length === 0}
                empty={
                    <EmptyState
                        title="No pending devices"
                        description="Newly discovered devices will appear here. Use “Scan for Devices” to check again."
                    />
                }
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
                                            c="red"
                                            onClick={() => confirmIgnore(device)}
                                            loading={ignore.isPending && ignore.variables?.device.deviceId === device.deviceId}
                                        >
                                            Ignore
                                        </Button>
                                        <Button onClick={() => setAccepting(device)}>Accept…</Button>
                                    </AdminOnly>
                                }
                            />
                        ))}
                    </Stack>
                )}
            </QueryContent>

            {accepting && <AcceptDeviceModal device={accepting} onClose={() => setAccepting(null)} />}
        </Stack>
    );
}