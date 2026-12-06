import { Code, Stack, Text } from '@mantine/core';
import type { ActionDto, ConditionDto, TriggerDto } from '../../api/types';

const withoutNulls = (_key: string, value: unknown) => (value === null ? undefined : value);

export function RuleItem({ dto }: { dto: TriggerDto | ConditionDto | ActionDto }) {
    const {$type, ...rest} = dto;
    return (
        <Stack gap={4}>
            <Text fw={700} size="sm">
                {$type}
            </Text>
            <Code block fz="xs" style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', }}>
                {JSON.stringify(rest, withoutNulls, 2)}
            </Code>
        </Stack>
    );
}