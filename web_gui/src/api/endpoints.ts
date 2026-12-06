import type {
    AutomationDto,
    AutomationLogResponse,
    CreateUserRequest,
    DeviceDetailsResponse,
    DeviceResponse,
    DeviceStatus,
    LoginRequest,
    LoginResponse,
    SensorReadingResponse,
    UpdateMeRequest,
    UpdateUserRequest,
    UserResponse,
    UserRole,
    Uuid
} from './types.ts';
import { apiFetch } from './client.ts';

export async function login(request: LoginRequest): Promise<LoginResponse> {
    const data = await apiFetch<LoginResponse>('/auth', { method: 'POST', body: request, auth: false });
    if (!data?.token) throw new Error('The login response did not contain a token.');
    return data;
}

export const getMe = (signal?: AbortSignal) => apiFetch<UserResponse>('/api/me', { signal });

export const updateMe = (body: UpdateMeRequest) =>
    apiFetch<UserResponse>('/api/me', { method: 'PATCH', body });

export const getUsers = (roles?: UserRole[], signal?: AbortSignal) =>
    apiFetch<UserResponse[]>('/api/users', { query: { role: roles }, signal });

export const createUser = (body: CreateUserRequest) =>
    apiFetch<UserResponse>('/api/users', { method: 'POST', body });

export const updateUser = (userId: Uuid, body: UpdateUserRequest) =>
    apiFetch<UserResponse>(`/api/users/${encodeURIComponent(userId)}`, { method: 'PATCH', body });

export const deleteUser = (userId: Uuid) =>
    apiFetch<void>(`/api/users/${encodeURIComponent(userId)}`, { method: 'DELETE' });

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

export const invokeFunction = (functionId: Uuid, arg?: boolean | number | string, wakeAfter?: number) =>
    apiFetch<void>(`/api/functions/${encodeURIComponent(functionId)}/invoke`, {
        method: 'POST',
        query: { wakeAfter },
        body: arg === undefined ? undefined : { arg },
    });

export const getSensorReadings = (sensorId: Uuid, from: Date, to: Date, signal?: AbortSignal) =>
    apiFetch<SensorReadingResponse[]>(`/api/sensors/${encodeURIComponent(sensorId)}/readings`, {
        query: { from: from.toISOString(), to: to.toISOString() },
        signal,
    });

export const getAutomationLogs = (from: Date, to: Date, signal?: AbortSignal) =>
    apiFetch<AutomationLogResponse[]>('/api/automations/logs', {
        query: { from: from.toISOString(), to: to.toISOString() },
        signal,
    });

export const getAutomations = (signal?: AbortSignal) =>
    apiFetch<AutomationDto[]>('/api/automations', { signal });

export const validateAutomations = (rules: AutomationDto[]) =>
    apiFetch<void>('/api/automations/validate', { method: 'POST', body: rules });

export const applyAutomations = (rules: AutomationDto[]) =>
    apiFetch<void>('/api/automations/apply', { method: 'POST', body: rules });
