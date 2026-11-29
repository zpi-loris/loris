import type { DeviceDetailsResponse, DeviceStatus } from "./types.ts";
import { apiFetch } from "./client.ts";

export const getDevices = (status?: DeviceStatus[], signal?: AbortSignal) =>
    apiFetch<DeviceDetailsResponse[]>('/api/devices', { query: { status }, signal });