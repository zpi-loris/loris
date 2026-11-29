import type { ReactNode } from 'react';
import { Group, Stack, Text, Title } from '@mantine/core';

export function PageHeader({ title, description, actions }: {
    title: ReactNode;
    description?: ReactNode;
    actions?: ReactNode;
}) {
    return (
        <Group justify="space-between" align="flex-start" wrap="nowrap">
            <Stack gap={4}>
                <Title order={1} fz={32}>
                    {title}
                </Title>
                {description && <Text c="dimmed">{description}</Text>}
            </Stack>
            {actions && (
                <Group gap="sm" wrap="nowrap">
                    {actions}
                </Group>
            )}
        </Group>
    );
}
