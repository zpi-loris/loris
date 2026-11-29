import type { DeviceStatus } from './types';

export const queryKeys = {
    devices: (status?: DeviceStatus[]) =>
        ['devices', status ? [...status].sort().join(',') : 'all'] as const,
};