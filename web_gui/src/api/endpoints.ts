import type { DeviceDetailsResponse, DeviceResponse, DeviceStatus, SensorReadingResponse, Uuid } from "./types.ts";
import { apiFetch } from "./client.ts";

export const getDevices = (status?: DeviceStatus[], signal?: AbortSignal) =>
    apiFetch<DeviceDetailsResponse[]>('/api/devices', { query: { status }, signal });

export const renameDevice = (deviceId: Uuid, newFriendlyName: string) =>
    apiFetch<DeviceResponse>(`/api/devices/by-id/${encodeURIComponent(deviceId)}`, {
        method: 'PATCH',
        body: { newFriendlyName },
    });

export const acceptDevice = (deviceId: Uuid) =>
    apiFetch<DeviceResponse>(`/api/devices/by-id/${encodeURIComponent(deviceId)}/accept`, { method: 'POST' });

export const ignoreDevice = (deviceId: Uuid, revert = false) =>
    apiFetch<DeviceResponse>(`/api/devices/by-id/${encodeURIComponent(deviceId)}/ignore`, {
        method: 'POST',
        query: { revert },
    });

export const disconnectDevice = (deviceId: Uuid, force = false) =>
    apiFetch<DeviceResponse>(`/api/devices/by-id/${encodeURIComponent(deviceId)}/disconnect`, {
        method: 'POST',
        query: { force },
    });

export const invokeFunction = (functionId: Uuid, arg?: boolean | number | string) =>
    apiFetch<void>(`/api/functions/${encodeURIComponent(functionId)}/invoke`, {
        method: 'POST',
        body: { arg: arg === undefined ? '' : arg },
    });

export const getSensorReadings = (sensorId: Uuid, from: Date, to: Date, signal?: AbortSignal) =>
    apiFetch<SensorReadingResponse[]>(`/api/sensors/${encodeURIComponent(sensorId)}/readings`, {
        query: { from: from.toISOString(), to: to.toISOString() },
        signal,
    });
