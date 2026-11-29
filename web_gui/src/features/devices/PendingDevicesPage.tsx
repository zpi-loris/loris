import { Button, Stack } from "@mantine/core";
import { PageHeader } from "../../components/PageHeader.tsx";
import { IconRadar } from "@tabler/icons-react";
import { useDevices } from "./hooks.ts";
import { useManualRefresh } from "../../utils/useManualRefresh.ts";
import { EmptyState, QueryContent } from "../../components/QueryState.tsx";
import { DeviceSummaryCard } from "./DeviceSummaryCard.tsx";

export function PendingDevicesPage() {
    const query = useDevices(['pending']);
    const [scanning, scan] = useManualRefresh(query.refetch);

    return (
        <Stack gap="lg">
            <PageHeader
                title="Discovered Pending Devices"
                description="Review newly discovered devices ready for connection"
                actions={
                    <Button variant="default" leftSection={<IconRadar size={18} />} loading={scanning} onClick={scan}>
                        Scan for Devices
                    </Button>
                }
            />

            <QueryContent
                query={query}
                isEmpty={(devices) => devices.length === 0}
                empty={
                    <EmptyState
                        title="No pending devices"
                        description="Newly discovered devices will appear here. Use “Scan for Devices” to check again."
                    />
                }
            >
                {(devices) => (
                    <Stack gap="lg">
                        {devices.map((device) => (
                            <DeviceSummaryCard
                                key={device.deviceId}
                                device={device}
                                actions={<>
                                        <Button
                                            variant="default"
                                            c="red"
                                        >
                                            Ignore
                                        </Button>
                                        <Button>Accept…</Button>
                                    </>
                                }
                            />
                        ))}
                    </Stack>
                )}
            </QueryContent>
        </Stack>
    )
}