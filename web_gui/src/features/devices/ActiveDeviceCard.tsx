import { useState } from 'react';
import { Button, Card, Collapse, Divider, Group, Stack, Text, Title } from '@mantine/core';
import { modals } from '@mantine/modals';
import type { DeviceDetailsResponse } from '../../api/types';
import { CapabilitiesToggle } from './DeviceCapabilities';
import { useDisconnectDevice } from './hooks';
import { DevEuiBadge, LastSeenBadge } from "./DeviceBadges.tsx";
import { FunctionInvoker } from "./FunctionInvoker.tsx";

export function ActiveDeviceCard({ device, defaultExpanded = false }: {
    device: DeviceDetailsResponse;
    defaultExpanded?: boolean;
}) {
    const [expanded, setExpanded] = useState(defaultExpanded);
    const [hasOpened, setHasOpened] = useState(defaultExpanded);
    const disconnect = useDisconnectDevice();

    const sensors = device.sensors ?? [];
    const functions = device.functions ?? [];

    const toggle = () => {
        setExpanded((v) => !v);
        setHasOpened(true);
    };

    const confirmDisconnect = () =>
        modals.openConfirmModal({
            title: `Disconnect ${device.friendlyName}?`,
            centered: true,
            children: (
                <Text size="sm">
                    The device will stop sending sensor reports and go back to announcing its capabilities. It has to be accepted again before new readings are collected.
                </Text>
            ),
            labels: { confirm: 'Disconnect', cancel: 'Cancel' },
            confirmProps: { color: 'red' },
            onConfirm: () => disconnect.mutate(device),
        });

    return (
        <Card>
            <Group justify="space-between" align="flex-start" wrap="nowrap">
                <Stack gap={6}>
                    <div>
                        <DevEuiBadge devEui={device.devEui} />
                    </div>
                    <Title order={3}>{device.friendlyName}</Title>
                    {device.deviceName !== device.friendlyName && (
                        <Text size="xs" c="dimmed">
                            Device name: {device.deviceName}
                        </Text>
                    )}
                    <div>
                        <LastSeenBadge lastSeen={device.lastSeen} />
                    </div>
                </Stack>
                <Button variant="default" c="red" onClick={confirmDisconnect} loading={disconnect.isPending}>
                    Disconnect
                </Button>
            </Group>

            <Divider my="md" />

            <CapabilitiesToggle
                expanded={expanded}
                onToggle={toggle}
                sensorCount={sensors.length}
                functionCount={functions.length}
                showVerb={false}
            />

            <Collapse expanded={expanded}>
                {hasOpened && (
                    <Stack gap="lg" mt="md" className="capability-list">
                        {sensors.length > 0 && (
                            <Stack gap="sm">
                                <Text fw={700}>Sensors:</Text>
                            </Stack>
                        )}

                        {functions.length > 0 && (
                            <Stack gap="sm">
                                <Text fw={700}>Functions:</Text>
                                {functions.map((fn) => (
                                    <FunctionInvoker key={fn.functionId} fn={fn} />
                                ))}
                            </Stack>
                        )}
                    </Stack>
                )}
            </Collapse>
        </Card>
    );
}
