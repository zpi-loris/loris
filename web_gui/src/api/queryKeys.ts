import type { DeviceStatus } from './types';

export const queryKeys = {
    devicesRoot: ['devices'] as const,
    devices: (status?: DeviceStatus[]) =>
        ['devices', status ? [...status].sort().join(',') : 'all'] as const,
    readingsRoot: ['readings'] as const,
};