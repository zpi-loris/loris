import { useState } from 'react';
import { Badge, Collapse, Group, Stack, Text, UnstyledButton } from '@mantine/core';
import { IconChevronDown, IconChevronRight } from '@tabler/icons-react';
import type { DeviceDetailsResponse } from '../../api/types';

function formatCapabilities(sensorCount: number, functionCount: number): string {
    const parts: string[] = [];
    if (sensorCount > 0) parts.push(`Sensors (${sensorCount})`);
    if (functionCount > 0) parts.push(`Functions (${functionCount})`);
    return parts.length ? parts.join(' & ') : 'No sensors or functions';
}

export function CapabilitiesToggle({ expanded, onToggle, sensorCount, functionCount, showVerb = true }: {
    expanded: boolean;
    onToggle: () => void;
    sensorCount: number;
    functionCount: number;
    showVerb?: boolean;
}) {
    const disabled = sensorCount + functionCount === 0;
    const label = formatCapabilities(sensorCount, functionCount);
    const Icon = expanded ? IconChevronDown : IconChevronRight;
    return (
        <UnstyledButton onClick={onToggle} disabled={disabled} aria-expanded={expanded} style={{cursor: 'pointer'}}>
            <Group gap={6}>
                {!disabled && <Icon size={16} />}
                <Text fw={600} c={disabled ? 'dimmed' : undefined}>
                    {disabled ? label : showVerb ? `${expanded ? 'Hide' : 'View'} ${label}` : label}
                </Text>
            </Group>
        </UnstyledButton>
    );
}

const TypeBadge = ({ children }: { children: string }) => (
    <Badge variant="default" radius="sm" fw={500}>
        {children}
    </Badge>
);

export function DeviceCapabilities({ device }: { device: DeviceDetailsResponse }) {
    const [expanded, setExpanded] = useState(false);
    const sensors = device.sensors ?? [];
    const functions = device.functions ?? [];

    return (
        <Stack gap="sm">
            <CapabilitiesToggle
                expanded={expanded}
                onToggle={() => setExpanded((v) => !v)}
                sensorCount={sensors.length}
                functionCount={functions.length}
            />
            <Collapse expanded={expanded}>
                <Stack gap="md" className="capability-list" mt="xs">
                    {sensors.length > 0 && (
                        <Stack gap={6}>
                            <Text fw={700} size="sm">
                                Sensors:
                            </Text>
                            {sensors.map((sensor) => {
                                return (
                                    <Group key={sensor.sensorId} gap="xs">
                                        <Text size="sm">
                                            • <b>{sensor.name}</b> : {sensor.description}
                                        </Text>
                                        <TypeBadge>{sensor.valueType}</TypeBadge>
                                        {sensor.semantics && (
                                            <TypeBadge>{sensor.semantics}</TypeBadge>
                                        )}
                                        {sensor.unit && <TypeBadge>{`unit: ${sensor.unit}`}</TypeBadge>}
                                    </Group>
                                );
                            })}
                        </Stack>
                    )}
                    {functions.length > 0 && (
                        <Stack gap={6}>
                            <Text fw={700} size="sm">
                                Functions:
                            </Text>
                            {functions.map((fn) => (
                                <Group key={fn.functionId} gap="xs">
                                    <Text size="sm">
                                        • <b>{fn.name}</b> : {fn.description}
                                    </Text>
                                    <TypeBadge>{fn.argType}</TypeBadge>
                                </Group>
                            ))}
                        </Stack>
                    )}
                </Stack>
            </Collapse>
        </Stack>
    );
}
