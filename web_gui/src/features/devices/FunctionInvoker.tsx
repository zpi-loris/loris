import { useState, type FormEvent } from 'react';
import { Badge, Button, Group, NumberInput, Paper, Switch, Text, TextInput, Tooltip } from '@mantine/core';
import { IconPlayerPlay } from '@tabler/icons-react';
import type { FunctionResponse } from '../../api/types';
import { useInvokeFunction } from './hooks';
import { AdminOnly } from '../../auth/guards.tsx';

const MAX_WAKE_AFTER = 2147483647;

export function FunctionInvoker({ fn }: { fn: FunctionResponse }) {
    const invoke = useInvokeFunction();
    const [numberValue, setNumberValue] = useState<string | number>('');
    const [textValue, setTextValue] = useState('');
    const [boolValue, setBoolValue] = useState(false);
    const [wakeAfter, setWakeAfter] = useState<string | number>('');

    const isNumber = fn.argType === 'int' || fn.argType === 'float';
    const numberMissing = isNumber && (numberValue === '' || Number.isNaN(Number(numberValue)));
    const wakeAfterSeconds = wakeAfter === '' ? undefined : Number(wakeAfter);
    const wakeAfterInvalid = wakeAfterSeconds !== undefined && !(Number.isInteger(wakeAfterSeconds) && wakeAfterSeconds >= 1 && wakeAfterSeconds <= MAX_WAKE_AFTER);

    const getArg = (): boolean | number | string | undefined => {
        switch (fn.argType) {
            case 'void':
                return undefined;
            case 'bool':
                return boolValue;
            case 'int':
                return Math.trunc(Number(numberValue));
            case 'float':
                return Number(numberValue);
            default:
                return textValue;
        }
    };

    const handleSubmit = (event: FormEvent) => {
        event.preventDefault();
        if (numberMissing || wakeAfterInvalid) return;
        invoke.mutate({ fn, arg: getArg(), wakeAfter: wakeAfterSeconds });
    };

    let input = null;
    if (fn.argType === 'bool') {
        input = (
            <Switch
                checked={boolValue}
                onChange={(e) => setBoolValue(e.currentTarget.checked)}
                label={boolValue ? 'true' : 'false'}
            />
        );
    } else if (isNumber) {
        input = (
            <NumberInput
                placeholder="Enter argument"
                value={numberValue}
                onChange={setNumberValue}
                allowDecimal={fn.argType === 'float'}
                w={200}
                aria-label={`Argument for ${fn.name}`}
            />
        );
    } else if (fn.argType !== 'void') {
        input = (
            <TextInput
                placeholder="Enter argument"
                value={textValue}
                onChange={(e) => setTextValue(e.currentTarget.value)}
                w={220}
                aria-label={`Argument for ${fn.name}`}
            />
        );
    }

    return (
        <Paper withBorder p="sm" bg="gray.0">
            <form onSubmit={handleSubmit}>
                <Group justify="space-between" wrap="nowrap">
                    <Group gap="xs" wrap="wrap">
                        <Text fw={700}>{fn.name}</Text>
                        <Text c="dimmed">{fn.description}</Text>
                        <Badge variant="default" radius="sm" fw={500}>
                            {fn.argType}
                        </Badge>
                    </Group>
                    <AdminOnly>
                        <Group gap="sm" wrap="nowrap">
                            {input}
                            <Tooltip label="(Optional) Ask the device to wake after this many seconds">
                                <NumberInput
                                    placeholder="Wake after"
                                    value={wakeAfter}
                                    onChange={setWakeAfter}
                                    min={1}
                                    max={MAX_WAKE_AFTER}
                                    allowDecimal={false}
                                    allowNegative={false}
                                    suffix=" s"
                                    w={120}
                                    error={wakeAfterInvalid}
                                    aria-label={`Wake after (seconds) for ${fn.name}`}
                                />
                            </Tooltip>
                            <Button
                                type="submit"
                                leftSection={<IconPlayerPlay size={16}/>}
                                loading={invoke.isPending}
                                disabled={numberMissing}
                            >
                                Invoke
                            </Button>
                        </Group>
                    </AdminOnly>
                </Group>
            </form>
        </Paper>
    );
}
