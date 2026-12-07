import { Badge, Group, Paper, ScrollArea, Stack, Table, Text, Tooltip } from '@mantine/core';
import { IconCheck, IconX } from '@tabler/icons-react';
import type { AutomationLogResponse } from '../../api/types';
import { EmptyState, QueryContent } from '../../components/QueryState';
import { formatDateTime } from '../../utils/format';
import { RuleItem } from './RuleItem';
import { useAutomationLogs } from './hooks';

const Empty = () => <Text c="dimmed">-</Text>;

function ResultBadge({ log }: { log: AutomationLogResponse }) {
    if (log.succeed) {
        return (
            <Badge color="green" variant="light">
                Success
            </Badge>
        );
    }
    if (log.error) {
        return (
            <Stack gap={4}>
                <Badge color="red" variant="light">
                    Failed
                </Badge>
                <Text size="xs" c="red.8">
                    {log.error}
                </Text>
            </Stack>
        );
    }
    if (log.metConditions?.some((c) => !c.met)) {
        return (
            <Tooltip label="At least one condition was not met, so the action was not run">
                <Badge color="gray" variant="light">
                    Skipped
                </Badge>
            </Tooltip>
        );
    }
    return (
        <Badge color="red" variant="light">
            Failed
        </Badge>
    );
}

function Conditions({ log }: { log: AutomationLogResponse }) {
    const conditions = log.metConditions ?? [];
    if (conditions.length === 0) return <Empty />;
    return (
        <Stack gap={6}>
            {conditions.map((c, i) => (
                <Group key={i} gap={6} wrap="nowrap" align="flex-start">
                    <Tooltip label={c.met ? 'Met' : 'Not met'}>
                        {c.met ? (
                            <IconCheck size={16} color="var(--mantine-color-green-7)" style={{ flexShrink: 0, marginTop: 2 }} />
                        ) : (
                            <IconX size={16} color="var(--mantine-color-red-7)" style={{ flexShrink: 0, marginTop: 2 }} />
                        )}
                    </Tooltip>
                    <RuleItem dto={c.condition} />
                </Group>
            ))}
        </Stack>
    );
}

function LogTable({ logs }: { logs: AutomationLogResponse[] }) {
    return (
        <Paper withBorder style={{ overflow: 'hidden' }}>
            <ScrollArea.Autosize mah="calc(100vh - 280px)" type="auto">
                <Table stickyHeader striped highlightOnHover verticalSpacing="sm" horizontalSpacing="md">
                    <Table.Thead bg="gray.1">
                        <Table.Tr>
                            <Table.Th w={170}>Timestamp</Table.Th>
                            <Table.Th>Trigger</Table.Th>
                            <Table.Th>Conditions</Table.Th>
                            <Table.Th>Action</Table.Th>
                            <Table.Th w={140}>Result</Table.Th>
                        </Table.Tr>
                    </Table.Thead>
                    <Table.Tbody>
                        {logs.map((log, i) => (
                            <Table.Tr key={`${log.time}-${i}`} style={{ verticalAlign: 'top' }}>
                                <Table.Td>{log.time ? formatDateTime(log.time) : '—'}</Table.Td>
                                <Table.Td>{log.trigger ? <RuleItem dto={log.trigger} /> : <Empty />}</Table.Td>
                                <Table.Td>
                                    <Conditions log={log} />
                                </Table.Td>
                                <Table.Td>{log.action ? <RuleItem dto={log.action} /> : <Empty />}</Table.Td>
                                <Table.Td>
                                    <ResultBadge log={log} />
                                </Table.Td>
                            </Table.Tr>
                        ))}
                    </Table.Tbody>
                </Table>
            </ScrollArea.Autosize>
        </Paper>
    );
}

export function HistoryLogTab() {
    const query = useAutomationLogs();

    return (
        <QueryContent
            query={query}
            isEmpty={(logs) => logs.length === 0}
            empty={<EmptyState title="No automation runs" description="Nothing was triggered in the last 24 hours."/>}
        >
            {(logs) => <LogTable logs={logs}/>}
        </QueryContent>
    );
}