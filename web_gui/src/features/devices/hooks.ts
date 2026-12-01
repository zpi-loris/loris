import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
    acceptDevice,
    disconnectDevice,
    getDevices,
    ignoreDevice,
    invokeFunction,
    renameDevice,
} from '../../api/endpoints';
import { queryKeys } from '../../api/queryKeys';
import type { DeviceResponse, DeviceStatus, FunctionResponse } from '../../api/types';
import { REFETCH_INTERVAL_MS } from '../../config';
import { NameConflictError } from "../../utils/errors.ts";
import { ApiError } from "../../api/client.ts";
import { notifyError, notifySuccess } from "../../utils/notifications.ts";


export function useDevices(status: DeviceStatus[]) {
    return useQuery({
        queryKey: queryKeys.devices(status),
        queryFn: ({ signal }) => getDevices(status, signal),
        refetchInterval: REFETCH_INTERVAL_MS,
    });
}

function useInvalidateDevices() {
    const queryClient = useQueryClient();
    return () => queryClient.invalidateQueries({ queryKey: queryKeys.devicesRoot });
}

export function useAcceptDevice() {
    const invalidate = useInvalidateDevices();
    return useMutation({
        mutationFn: async ({ device, friendlyName }: { device: DeviceResponse; friendlyName: string }) => {
            const name = friendlyName.trim();
            if (name && name !== device.friendlyName) {
                try {
                    await renameDevice(device.deviceId, name);
                } catch (error) {
                    if (error instanceof ApiError && error.status === 409) throw new NameConflictError();
                    throw error;
                }
            }
            return acceptDevice(device.deviceId);
        },
        onSuccess: (device) => notifySuccess('Device accepted', `${device.friendlyName} is now active.`),
        onSettled: invalidate,
    });
}

export function useIgnoreDevice() {
    const invalidate = useInvalidateDevices();
    return useMutation({
        mutationFn: ({ device, revert }: { device: DeviceResponse; revert: boolean }) =>
            ignoreDevice(device.deviceId, revert),
        onSuccess: (_, { device, revert }) =>
            notifySuccess(
                revert ? 'Device restored' : 'Device ignored',
                revert
                    ? `${device.deviceName} is back in the pending devices.`
                    : `${device.deviceName} was moved to the ignored devices.`,
            ),
        onError: (error, { revert }) =>
            notifyError(revert ? 'Could not restore device' : 'Could not ignore device', error),
        onSettled: invalidate,
    });
}

export function useDisconnectDevice() {
    const invalidate = useInvalidateDevices();
    return useMutation({
        mutationFn: (device: DeviceResponse) =>
            disconnectDevice(device.deviceId, device.deviceStatus !== 'active'),
        onSuccess: (_, device) => notifySuccess('Device disconnected', device.friendlyName),
        onError: (error) => notifyError('Could not disconnect device', error),
        onSettled: invalidate,
    });
}

export function useInvokeFunction() {
    return useMutation({
        mutationFn: ({ fn, arg }: { fn: FunctionResponse; arg?: boolean | number | string }) =>
            invokeFunction(fn.functionId, arg),
        onSuccess: (_, { fn, arg }) =>
            notifySuccess(
                'Call scheduled',
                `${fn.name}(${arg === undefined ? '' : String(arg)}) was scheduled on the device.`,
            ),
        onError: (error, { fn }) => notifyError(`Could not invoke ${fn.name}`, error),
    });
}
