import type { DeviceStatus, Uuid } from './types';

export const queryKeys = {
    me: ['me'] as const,
    users: ['users'] as const,
    devicesRoot: ['devices'] as const,
    devices: (status?: DeviceStatus[]) =>
        ['devices', status ? [...status].sort().join(',') : 'all'] as const,
    readingsRoot: ['readings'] as const,
    readings: (sensorId: Uuid, range: string) =>
        ['readings', sensorId, range] as const,
    automations: ['automations'] as const,
    automationLogs: (range: string) => ['automations', 'logs', range] as const,
};