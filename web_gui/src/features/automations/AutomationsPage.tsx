import { Stack, Tabs } from '@mantine/core';
import { useNavigate } from 'react-router';
import { PageHeader } from '../../components/PageHeader.tsx';
import { HistoryLogTab } from './HistoryLogTab.tsx';
import { EmptyState, QueryContent } from '../../components/QueryState.tsx';
import { useAutomations } from './hooks.ts';
import { AutomationCard } from './AutomationCard.tsx';

type Tab = 'active' | 'history';
const TAB_PATHS: Record<Tab, string> = { active: '/automations', history: '/automations/logs' };

export function AutomationsPage({ tab }: { tab: Tab }) {
    const navigate = useNavigate();
    const query = useAutomations();

    return (
        <Stack gap="lg">
            <PageHeader
                title="Automations & Action History"
                description="View active automation rules and action history logs."
            />

            <Tabs value={tab} onChange={(value) => value && navigate(TAB_PATHS[value as Tab])}>
                <Tabs.List>
                    <Tabs.Tab value="active" style={{ cursor: 'pointer' }}>Active Automations</Tabs.Tab>
                    <Tabs.Tab value="history" style={{ cursor: 'pointer' }}>Automated Actions History Log</Tabs.Tab>
                </Tabs.List>
            </Tabs>

            {tab === 'active' ? (
                <QueryContent
                    query={query}
                    isEmpty={(rules) => rules.length === 0}
                    empty={<EmptyState title="No automations" description="No automation rules are applied right now." />}
                >
                    {(rules) => (
                        <Stack gap="lg">
                            {rules.map((rule) => (
                                <AutomationCard key={rule.id} automation={rule} />
                            ))}
                        </Stack>
                    )}
                </QueryContent>
            ) : (
                <HistoryLogTab />
            )}
        </Stack>
    );
}
