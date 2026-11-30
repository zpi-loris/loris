import type { ReactNode } from 'react';
import { Card, Divider, Group, Stack, Text, Title } from '@mantine/core';
import type { DeviceDetailsResponse } from '../../api/types';
import { DeviceCapabilities } from './DeviceCapabilities';
import { formatDateTime, formatDevEui } from "../../utils/format.ts";

export function DeviceSummaryCard({ device, actions }: {
    device: DeviceDetailsResponse;
    actions?: ReactNode;
}) {
    return (
        <Card>
            <Group justify="space-between" align="flex-start" wrap="nowrap">
                <Stack gap={6}>
                    <Title order={3}>{device.deviceName}</Title>
                    <Text size="xs" c="dimmed">
                        DevEUI: {formatDevEui(device.devEui)} · Last seen {formatDateTime(device.lastSeen)}
                    </Text>
                </Stack>
                {actions && (
                    <Group gap="sm" wrap="nowrap">
                        {actions}
                    </Group>
                )}
            </Group>
            <Divider my="md" />
            <DeviceCapabilities device={device} />
        </Card>
    );
}