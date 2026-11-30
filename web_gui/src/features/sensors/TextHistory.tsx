import { Code, ScrollArea, Table, Text } from '@mantine/core';
import { formatDateTime } from '../../utils/format';
import type { RawPoint } from './readings';
import { ChartEmpty } from './SensorCharts';

const MAX_ROWS = 1000;

export function TextHistory({ points }: { points: RawPoint[]} ) {
    if (points.length === 0) return <ChartEmpty />;

    const rows = points.slice(-MAX_ROWS).reverse();
    const hidden = points.length - rows.length;

    return (
        <div style={{ background: 'white', borderRadius: 8, border: '1px solid var(--mantine-color-gray-3)' }}>
            <ScrollArea.Autosize mah={260}>
                <Table striped stickyHeader verticalSpacing={6} fz="sm">
                    <Table.Thead>
                        <Table.Tr>
                            <Table.Th w={200}>Time</Table.Th>
                            <Table.Th>Value</Table.Th>
                        </Table.Tr>
                    </Table.Thead>
                    <Table.Tbody>
                        {rows.map((point, i) => (
                            <Table.Tr key={`${point.t}-${i}`}>
                                <Table.Td>{formatDateTime(point.t)}</Table.Td>
                                <Table.Td>
                                    <Code>{String(point.value)}</Code>
                                </Table.Td>
                            </Table.Tr>
                        ))}
                    </Table.Tbody>
                </Table>
            </ScrollArea.Autosize>
            <Text size="xs" c="dimmed" px="sm" py={6}>
                {points.length} reading{points.length === 1 ? '' : 's'}
                {hidden > 0 && ` · showing the newest ${MAX_ROWS}, choose a shorter period to see older ones`}
            </Text>
        </div>
    );
}