import { Group, SegmentedControl, Text } from '@mantine/core';
import { isTimeRangeKey, TIME_RANGES, type TimeRangeKey } from '../features/sensors/timeRange';

export function TimeRangeControl({ value, onChange }: {
    value: TimeRangeKey;
    onChange: (value: TimeRangeKey) => void;
}) {
    return (
        <Group gap="xs" wrap="nowrap">
            <Text size="sm" c="dimmed">
                Last
            </Text>
            <SegmentedControl
                size="xs"
                value={value}
                onChange={(v) => isTimeRangeKey(v) && onChange(v)}
                data={TIME_RANGES.map((r) => ({ value: r.value, label: r.label }))}
            />
        </Group>
    );
}