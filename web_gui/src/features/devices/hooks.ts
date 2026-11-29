import { useQuery } from '@tanstack/react-query';
import { getDevices, } from '../../api/endpoints';
import { queryKeys } from '../../api/queryKeys';
import type { DeviceStatus } from '../../api/types';
import { REFETCH_INTERVAL_MS } from '../../config';


export function useDevices(status: DeviceStatus[]) {
    return useQuery({
        queryKey: queryKeys.devices(status),
        queryFn: ({ signal }) => getDevices(status, signal),
        refetchInterval: REFETCH_INTERVAL_MS,
    });
}