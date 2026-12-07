import { parse, stringify } from 'yaml';
import type { AutomationDto } from '../../api/types';

type Fields = Record<string, unknown>;
type RuleItem = { $type: string } & Fields;

const SECTIONS = ['triggers', 'conditions', 'actions'] as const;

function withoutNulls(value: unknown): unknown {
    if (Array.isArray(value)) {
        return value.map(withoutNulls);
    }
    if (typeof value === 'object' && value !== null) {
        return Object.fromEntries(
            Object.entries(value)
                .filter(([, v]) => v !== null && v !== undefined)
                .map(([k, v]) => [k, withoutNulls(v)]),
        );
    }
    return value;
}

const itemToYaml = ({ $type, ...fields }: RuleItem) => ({ [$type]: withoutNulls(fields) });

export function automationsToYaml(rules: AutomationDto[]): string {
    const yamlRules = rules.map((rule) => {
        const result = { ...(withoutNulls(rule) as Fields) };
        for (const section of SECTIONS) {
            result[section] = ((rule[section] ?? []) as RuleItem[]).map(itemToYaml);
        }
        return result;
    });

    return stringify(yamlRules, {
        lineWidth: 0,
        aliasDuplicateObjects: false,
    });
}

export function ruleItemToYaml(item: { $type: string }): string {
    return stringify(itemToYaml(item), {
        lineWidth: 0,
        aliasDuplicateObjects: false,
    }).trimEnd();
}

export function yamlToAutomations(text: string): AutomationDto[] {
    const rules = (parse(text) ?? []) as Fields[];

    return rules.map((rule) => {
        const result = { ...(withoutNulls(rule) as Fields) };
        for (const section of SECTIONS) {
            result[section] = ((rule[section] ?? []) as Fields[]).map((item) => {
                const [$type, fields] = Object.entries(item)[0];
                return { $type, ...(withoutNulls(fields ?? {}) as Fields) };
            });
        }
        return result as unknown as AutomationDto;
    });
}