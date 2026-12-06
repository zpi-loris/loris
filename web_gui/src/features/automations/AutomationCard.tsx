import { Card, Divider, SimpleGrid, Stack, Text, Title } from '@mantine/core';
import type { AutomationDto } from '../../api/types';
import { RuleColumn } from './RuleColumn.tsx';

export function AutomationCard({ automation }: { automation: AutomationDto }) {
    return (
        <Card>
            <Stack gap={2}>
                <Title order={3}>{automation.name}</Title>
                <Text size="xs" c="dimmed" ff="monospace">
                    ID: {automation.id}
                </Text>
            </Stack>
            <Divider my="md" />
            <SimpleGrid cols={3} spacing="md">
                <RuleColumn label="Triggers" items={automation.triggers ?? []} emptyText="No triggers" />
                <RuleColumn label="Conditions" items={automation.conditions ?? []} emptyText="No conditions" />
                <RuleColumn label="Actions" items={automation.actions ?? []} emptyText="No actions" />
            </SimpleGrid>
        </Card>
    );
}