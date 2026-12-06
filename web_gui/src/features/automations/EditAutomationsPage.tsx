import { Alert, Button, Code, Group, List, Modal, Paper, Stack, Text } from '@mantine/core';
import { IconArrowLeft, IconChecks, IconDeviceFloppy } from '@tabler/icons-react';
import { useEffect, useRef, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { getErrorMessage, getValidationMessages } from '../../utils/errors';
import { useBlocker, useNavigate } from 'react-router';
import { useAutomations } from './hooks';
import { notifySuccess } from '../../utils/notifications.ts';
import { parseDocument } from 'yaml';
import { ApiError } from '../../api/client';
import { applyAutomations, validateAutomations } from '../../api/endpoints';
import CodeMirror from '@uiw/react-codemirror';
import { linter, lintGutter, type Diagnostic } from '@codemirror/lint';
import { yaml } from '@codemirror/lang-yaml';
import { automationsToYaml, yamlToAutomations } from './yamlFormat';
import { queryKeys } from '../../api/queryKeys';
import type { AutomationDto, AutomationProblemDetails, InvalidRule } from '../../api/types';
import { PageHeader } from '../../components/PageHeader';
import { ErrorState, LoadingState } from '../../components/QueryState';
import { stringifyValue } from '../../utils/format';

const yamlSyntaxLinter = linter((view) => {
    const length = view.state.doc.length;
    return parseDocument(view.state.doc.toString()).errors.map((error): Diagnostic => {
        const from = Math.min(error.pos[0], length);
        return {
            from,
            to: Math.min(Math.max(error.pos[1], from + 1), length),
            severity: 'error',
            message: error.message,
        };
    });
});

const EXTENSIONS = [yaml(), yamlSyntaxLinter, lintGutter()];

type Result =
    | { kind: 'parse'; message: string }
    | { kind: 'valid' }
    | { kind: 'invalid'; title: string; detail: string | null; rules: InvalidRule[] }
    | { kind: 'error'; message: string; messages: string[] };

function toResult(error: unknown): Result {
    const problem = error instanceof ApiError ? (error.problem as AutomationProblemDetails | null) : null;
    if (Array.isArray(problem?.invalidRules) && problem.invalidRules.length > 0) {
        return {
            kind: 'invalid',
            title: problem.title ?? 'Automation rules are invalid',
            detail: problem.detail ?? null,
            rules: problem.invalidRules,
        };
    }
    return { kind: 'error', message: getErrorMessage(error), messages: getValidationMessages(error) };
}

function ResultPanel({ result }: { result: Result }) {
    switch (result.kind) {
        case 'valid':
            return (
                <Alert color="green" variant="light" title="Valid">
                    Rules have been validated. Click "Save Changes" to apply them.
                </Alert>
            );
        case 'parse':
            return (
                <Alert color="red" variant="light" title="Invalid YAML">
                    <Text size="sm" style={{ whiteSpace: 'pre-wrap' }}>
                        {result.message}
                    </Text>
                </Alert>
            );
        case 'error':
            return (
                <Alert color="red" variant="light" title="Request failed">
                    {result.messages.length > 0 ? (
                        <List size="sm" spacing={2}>
                            {result.messages.map((message) => (
                                <List.Item key={message}>{message}</List.Item>
                            ))}
                        </List>
                    ) : (
                        <Text size="sm">{result.message}</Text>
                    )}
                </Alert>
            );
        case 'invalid':
            return (
                <Alert color="red" variant="light" title={result.title}>
                    <Stack gap="sm">
                        {result.detail && <Text size="sm">{result.detail}</Text>}
                        {result.rules.map((rule) => (
                            <div key={rule.id}>
                                <Text size="sm" fw={700}>
                                    {rule.name}{' '}
                                    <Text span size="xs" c="dimmed" ff="monospace">
                                        ({rule.id})
                                    </Text>
                                </Text>
                                <List size="sm" spacing={2}>
                                    {(rule.errors ?? []).map((err, i) => (
                                        <List.Item key={i}>
                                            <Code>{err.pointer}</Code> {err.details}
                                            {err.value !== undefined && err.value !== null && (
                                                <Text span c="dimmed">
                                                    {' '}
                                                    (value: <Code>{stringifyValue(err.value)}</Code>)
                                                </Text>
                                            )}
                                        </List.Item>
                                    ))}
                                </List>
                            </div>
                        ))}
                    </Stack>
                </Alert>
            );
    }
}

export function EditAutomationsPage() {
    const navigate = useNavigate();
    const queryClient = useQueryClient();
    const query = useAutomations();

    const [original, setOriginal] = useState<string | null>(null);
    const [text, setText] = useState('');
    const [result, setResult] = useState<Result | null>(null);
    const leavingAfterSave = useRef(false);

    useEffect(() => {
        if (original === null && query.data) {
            const initial = automationsToYaml(query.data);
            setOriginal(initial);
            setText(initial);
        }
    }, [original, query.data]);

    const dirty = original !== null && text !== original;

    const blocker = useBlocker(
        ({ currentLocation, nextLocation }) =>
            dirty && !leavingAfterSave.current && currentLocation.pathname !== nextLocation.pathname,
    );

    useEffect(() => {
        if (!dirty) return;
        const handler = (e: BeforeUnloadEvent) => e.preventDefault();
        window.addEventListener('beforeunload', handler);
        return () => window.removeEventListener('beforeunload', handler);
    }, [dirty]);

    const validate = useMutation({
        mutationFn: validateAutomations,
        onSuccess: () => setResult({ kind: 'valid' }),
        onError: (error) => setResult(toResult(error)),
    });

    const apply = useMutation({
        mutationFn: applyAutomations,
        onSuccess: async () => {
            notifySuccess('Automations saved', 'The new rules have been applied.');
            await queryClient.invalidateQueries({ queryKey: queryKeys.automations });
            leavingAfterSave.current = true;
            navigate('/automations');
        },
        onError: (error) => setResult(toResult(error)),
    });

    const withRules = (fn: (rules: AutomationDto[]) => void) => {
        let rules: AutomationDto[];
        try {
            rules = yamlToAutomations(text);
        } catch (error) {
            setResult({ kind: 'parse', message: getErrorMessage(error) });
            return;
        }
        fn(rules);
    };

    let content = null;
    if (original === null) {
        content =
            query.isPending || query.data ? (
                <LoadingState label="Loading current rules..." />
            ) : (
                <ErrorState error={query.error} onRetry={() => void query.refetch()} />
            );
    }

    return (
        <Stack gap="lg">
            <PageHeader
                title="Edit Automations"
                description="Edit the automation rules as YAML. Validate before applying to see compiler errors."
                actions={
                    <Button variant="subtle" leftSection={<IconArrowLeft size={18} />} onClick={() => navigate('/automations')}>
                        Back
                    </Button>
                }
            />

            {content ?? (
                <>
                    {dirty && (
                        <Text size="sm" c="orange.7" fw={600} ta="right">
                            Unsaved changes
                        </Text>
                    )}

                    <Paper withBorder style={{ overflow: 'hidden' }}>
                        <CodeMirror
                            value={text}
                            height="60vh"
                            extensions={EXTENSIONS}
                            onChange={(value) => {
                                setText(value);
                                if (result) setResult(null);
                            }}
                            basicSetup={{ foldGutter: true, highlightActiveLine: true }}
                        />
                    </Paper>

                    {result && <ResultPanel result={result} />}

                    <Group justify="flex-end">
                        <Button
                            variant="default"
                            leftSection={<IconChecks size={18} />}
                            loading={validate.isPending}
                            disabled={apply.isPending}
                            onClick={() => withRules((rules) => validate.mutate(rules))}
                        >
                            Validate
                        </Button>
                        <Button
                            leftSection={<IconDeviceFloppy size={18} />}
                            loading={apply.isPending}
                            disabled={validate.isPending || !dirty}
                            onClick={() => withRules((rules) => apply.mutate(rules))}
                        >
                            Apply Changes
                        </Button>
                    </Group>
                </>
            )}

            <Modal
                opened={blocker.state === 'blocked'}
                onClose={() => blocker.reset?.()}
                title="Discard unsaved changes?"
                centered
            >
                <Group justify="flex-end" mt="lg">
                    <Button variant="default" onClick={() => blocker.reset?.()}>
                        Keep editing
                    </Button>
                    <Button color="red" onClick={() => blocker.proceed?.()}>
                        Discard
                    </Button>
                </Group>
            </Modal>
        </Stack>
    );
}