import { useCallback, useState } from 'react';

export function useManualRefresh(refresh: () => Promise<unknown>) {
    const [refreshing, setRefreshing] = useState(false);
    const run = useCallback(async () => {
        setRefreshing(true);
        try {
            await refresh();
        } finally {
            setRefreshing(false);
        }
    }, [refresh]);
    return [refreshing, run] as const;
}
