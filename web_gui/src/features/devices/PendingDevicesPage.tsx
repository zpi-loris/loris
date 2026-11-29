import { Button, Stack } from "@mantine/core";
import { PageHeader } from "../../components/PageHeader.tsx";
import { IconRadar } from "@tabler/icons-react";

export function PendingDevicesPage() {
    return (
        <Stack gap="lg">
            <PageHeader
                title="Discovered Pending Devices"
                description="Review newly discovered devices ready for connection"
                actions={
                    <Button variant="default" leftSection={<IconRadar size={18} />}>
                        Scan for Devices
                    </Button>
                }
            />
        </Stack>
    )
}