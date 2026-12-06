import { useQuery } from '@tanstack/react-query';
import { getAutomationLogs, getAutomations } from '../../api/endpoints';
import { queryKeys } from '../../api/queryKeys';
import { REFETCH_INTERVAL_MS } from '../../config.ts';

const DAY_MS = 24 * 3600000;

const timeOf = (iso?: string) => Date.parse(iso ?? '') || 0;

export function useAutomationLogs() {
    return useQuery({
        queryKey: queryKeys.automationLogs('last-24h'),
        queryFn: async ({ signal }) => {
            const to = Date.now();
            const logs = await getAutomationLogs(new Date(to - DAY_MS), new Date(to), signal);
            return [...logs].sort((a, b) => timeOf(b.time) - timeOf(a.time));
        },
        refetchInterval: REFETCH_INTERVAL_MS,
    });
}

export function useAutomations() {
    return useQuery({
        queryKey: queryKeys.automations,
        queryFn: ({ signal }) => getAutomations(signal),
        refetchInterval: 30_000,
    });
}
