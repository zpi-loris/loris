import { Code } from '@mantine/core';
import type { ActionDto, ConditionDto, TriggerDto } from '../../api/types';
import { ruleItemToYaml } from './yamlFormat.ts';

export function RuleItem({ dto }: { dto: TriggerDto | ConditionDto | ActionDto }) {
    return (
        <Code block fz="xs">
            {ruleItemToYaml(dto)}
        </Code>
    );
}