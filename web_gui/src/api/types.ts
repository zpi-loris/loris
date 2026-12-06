export type Uuid = string;
export type IsoDateTime = string;
export type NumberLike = number | string;

export type DeviceStatus = 'pending' | 'ignored' | 'active' | 'disconnected';
export type SensorValueType = 'unspecified' | 'int' | 'float' | 'text' | 'bool';
export type FuncArgType = 'unspecified' | 'void' | 'int' | 'float' | 'string' | 'bool';

export interface ProblemDetails {
    type?: string | null;
    title?: string | null;
    status?: NumberLike | null;
    detail?: string | null;
    instance?: string | null;
}

export type SensorSemantics =
    | 'unspecified'
    | 'universal'
    | 'temperature'
    | 'pressure'
    | 'frequency'
    | 'moisture'
    | 'uptime'
    | 'area'
    | 'distance'
    | 'duration'
    | 'illuminance'
    | 'water'
    | 'weight'
    | 'aqi'
    | 'co2'
    | 'pm1'
    | 'pm25'
    | 'pm4'
    | 'pm10'
    | 'humidity'
    | 'windSpeed'
    | 'battery'
    | 'energy'
    | 'voltage'
    | 'current'
    | 'dataRate'
    | 'dataSize'
    | 'signalStrength'
    | 'ph'
    | 'potassium'
    | 'phosphorus'
    | 'nitrogen';

export interface ProblemDetails {
    type?: string | null;
    title?: string | null;
    status?: NumberLike | null;
    detail?: string | null;
    instance?: string | null;
}

export interface ValidationProblemDetails extends ProblemDetails {
    errors?: Record<string, string[]>;
}

export interface SensorResponse {
    sensorId: Uuid;
    deviceSensorId: NumberLike;
    name: string;
    description: string;
    unit?: string;
    valueType: SensorValueType;
    semantics: SensorSemantics;
}

export interface FunctionResponse {
    functionId: Uuid;
    deviceFunctionId: NumberLike;
    name: string;
    description: string;
    argType: FuncArgType;
}

export interface DeviceResponse {
    deviceId: Uuid;
    devEui: string;
    deviceName: string;
    friendlyName: string;
    lastSeen: IsoDateTime;
    deviceStatus: DeviceStatus;
}

export interface DeviceDetailsResponse extends DeviceResponse {
    functions?: FunctionResponse[];
    sensors?: SensorResponse[];
}

export type ReadingValue = boolean | number | string;

export interface SensorReadingResponse {
    time?: IsoDateTime;
    value?: ReadingValue;
}

export interface LoginRequest {
    username: string;
    password: string;
}

export interface LoginResponse {
    token: string;
    expiresAt: IsoDateTime;
}

export type UserRole = 'admin' | 'viewer';

export interface UserResponse {
    id: Uuid;
    username: string;
    role: UserRole;
}

export interface UpdateMeRequest {
    username?: string | null;
    password?: string | null;
}

export interface CreateUserRequest {
    username: string;
    password: string;
    role: UserRole;
}

export interface UpdateUserRequest {
    username?: string | null;
    password?: string | null;
    role?: UserRole | null;
}
