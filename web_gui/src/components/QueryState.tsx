import type { ReactNode } from 'react';
import { Alert, Button, Center, Group, Loader, Paper, Stack, Text } from '@mantine/core';
import { IconAlertTriangle } from '@tabler/icons-react';
import type { UseQueryResult } from '@tanstack/react-query';
import { getErrorMessage } from '../utils/errors';

export function LoadingState({ label = 'Loading…' }: { label?: string }) {
    return (
        <Center py="xl">
            <Group gap="sm">
                <Loader size="sm" />
                <Text c="dimmed">{label}</Text>
            </Group>
        </Center>
    );
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
    return (
        <Alert color="red" icon={<IconAlertTriangle size={18} />} title="Could not load data">
            <Stack gap="sm" align="flex-start">
                <Text size="sm">{getErrorMessage(error)}</Text>
                {onRetry && (
                    <Button size="xs" variant="white" color="red" onClick={onRetry}>
                        Try again
                    </Button>
                )}
            </Stack>
        </Alert>
    );
}

export function EmptyState({ title, description, action }: {
    title: string;
    description?: ReactNode;
    action?: ReactNode;
}) {
    return (
        <Paper withBorder p="xl" style={{ borderStyle: 'dashed' }}>
            <Stack align="center" gap="xs">
                <Text fw={600}>{title}</Text>
                {description && (
                    <Text c="dimmed" size="sm" ta="center">
                        {description}
                    </Text>
                )}
                {action}
            </Stack>
        </Paper>
    );
}

export function QueryContent<T>({ query, isEmpty, empty, children }: {
    query: UseQueryResult<T>;
    isEmpty?: (data: T) => boolean;
    empty?: ReactNode;
    children: (data: T) => ReactNode;
}) {
    if (query.isPending) return <LoadingState />;
    if (query.data === undefined) {
        return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
    }
    return (
        <>
            {query.isError && (
                <Alert color="yellow" variant="light" mb="md">
                    Showing cached data – the latest refresh failed: {getErrorMessage(query.error)}
                </Alert>
            )}
            {isEmpty?.(query.data) && empty !== undefined ? empty : children(query.data)}
        </>
    );
}