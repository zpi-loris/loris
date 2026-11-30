import { Badge, Tooltip } from '@mantine/core';
import { formatDateTime, formatDevEui, formatMinutesAgo } from '../../utils/format.ts';
import { ONLINE_THRESHOLD_MINUTES } from '../../config.ts';
import { useNow } from '../../utils/useNow.ts';

export function DevEuiBadge({ devEui }: { devEui: string }) {
    const formattedDevEui = formatDevEui(devEui);
    return (
        <Badge
            variant="default"
            radius="sm"
            size="lg"
            ff="monospace"
            fw={600}
        >
            {formattedDevEui}
        </Badge>
    );
}

export function LastSeenBadge({ lastSeen }: { lastSeen: string }) {
    const now = useNow(10000);
    const seenAt = Date.parse(lastSeen);

    if (Number.isNaN(seenAt)) {
        return (
            <Badge color="gray" variant="light" radius="sm">
                Offline
            </Badge>
        );
    }

    const minutesAgo = Math.max(0, Math.floor((now - seenAt) / 60_000));
    const online = minutesAgo < ONLINE_THRESHOLD_MINUTES;

    return (
        <Tooltip label={`Last seen ${formatDateTime(seenAt)}`}>
            <Badge color={online ? 'green' : 'orange'} variant="light" radius="sm" size="lg">
                {online ? 'Online' : `Last seen ${formatMinutesAgo(minutesAgo)}`}
            </Badge>
        </Tooltip>
    );
}
