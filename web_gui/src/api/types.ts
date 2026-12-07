export type Uuid = string;
export type IsoDateTime = string;
export type TimeSpanString = string;
export type NumberLike = number | string;

export type DeviceStatus = 'pending' | 'ignored' | 'active' | 'disconnected';
export type SensorValueType = 'unspecified' | 'int' | 'float' | 'text' | 'bool';
export type FuncArgType = 'unspecified' | 'void' | 'int' | 'float' | 'string' | 'bool';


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

export interface AutomationFieldError {
    pointer: string;
    value: unknown;
    details: string;
}

export interface InvalidRule {
    id: Uuid;
    name: string;
    errors?: AutomationFieldError[] | null;
}

export interface AutomationProblemDetails extends ProblemDetails {
    invalidRules?: InvalidRule[];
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

export interface TimeMap {
    hour: NumberLike;
    minute?: NumberLike;
}

export type TimeValue = TimeSpanString | TimeMap;

export interface UnknownRuleItemDto {
    $type: string;
    [key: string]: unknown;
}

export interface TimeTriggerDto {
    $type: 'time';
    time: TimeValue;
}

export interface SensorCrossedTriggerDto {
    $type: 'sensor-crossed';
    device: string;
    sensor: string;
    value: NumberLike;
    topBottom?: boolean;
}

export interface SensorTriggerDto {
    $type: 'sensor';
    device: string;
    sensor: string;
    changed?: boolean;
    crossed?: NumberLike;
    'top-bottom'?: boolean;
    above?: NumberLike;
    below?: NumberLike;
    value?: ReadingValue;
}

export interface ExampleTriggerDto {
    $type: 'example';
    name: string;
    value: NumberLike;
}

export type KnownTriggerDto = TimeTriggerDto | SensorCrossedTriggerDto | SensorTriggerDto | ExampleTriggerDto;
export type TriggerDto = KnownTriggerDto | UnknownRuleItemDto;

export interface TimeConditionDto {
    $type: 'time';
    after?: TimeValue;
    before?: TimeValue;
}

export interface SensorConditionDto {
    $type: 'sensor';
    device: string;
    sensor: string;
    is?: ReadingValue;
    not?: ReadingValue;
    above?: NumberLike;
    below?: NumberLike;
}

export interface ExampleConditionDto {
    $type: 'example';
    name: string;
}

export type KnownConditionDto = TimeConditionDto | SensorConditionDto | ExampleConditionDto;
export type ConditionDto = KnownConditionDto | UnknownRuleItemDto;

export interface DeviceCallActionDto {
    $type: 'device-call';
    device: string;
    function: string;
    value?: ReadingValue;
    'wake-after'?: NumberLike | null;
}

export interface ExampleActionDto {
    $type: 'example';
    name: string;
}

export type KnownActionDto = DeviceCallActionDto | ExampleActionDto;
export type ActionDto = KnownActionDto | UnknownRuleItemDto;

export interface AutomationDto {
    id: Uuid;
    name: string;
    triggers: TriggerDto[];
    conditions: ConditionDto[];
    actions: ActionDto[];
}

export interface MetConditionResponse {
    condition: ConditionDto;
    met: boolean;
}

export interface AutomationLogResponse {
    trigger?: TriggerDto;
    time?: IsoDateTime;
    metConditions?: MetConditionResponse[];
    action?: ActionDto;
    succeed?: boolean;
    error?: string | null;
}