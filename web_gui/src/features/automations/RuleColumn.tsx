import { Divider, Paper, Stack, Text } from '@mantine/core';
import type { ActionDto, ConditionDto, TriggerDto } from '../../api/types';
import { RuleItem } from './RuleItem';

export function RuleColumn({ label, items, emptyText }: {
    label: string;
    items: (TriggerDto | ConditionDto | ActionDto)[];
    emptyText: string;
}) {
    return (
        <Paper withBorder p="md" bg="gray.0">
            <Text size="sm" fw={700} c="dimmed" mb={6}>
                {label}
            </Text>
            {items.length === 0 ? (
                <Text size="sm" c="dimmed">
                    {emptyText}
                </Text>
            ) : (
                <Stack gap="sm">
                    {items.map((item, i) => (
                        <div key={i}>
                            {i > 0 && <Divider mb="sm" />}
                            <RuleItem dto={item} />
                        </div>
                    ))}
                </Stack>
            )}
        </Paper>
    );
}