import { Tabs } from '@mantine/core';
import { IconEyeOff, IconInbox } from '@tabler/icons-react';
import { useLocation, useNavigate } from 'react-router';

export function DeviceListTabs() {
    const { pathname } = useLocation();
    const navigate = useNavigate();

    return (
        <Tabs value={pathname} onChange={(value) => value && navigate(value)}>
            <Tabs.List>
                <Tabs.Tab value="/devices/pending" leftSection={<IconInbox size={16} />}>
                    Pending
                </Tabs.Tab>
                <Tabs.Tab value="/devices/ignored" leftSection={<IconEyeOff size={16} />}>
                    Ignored
                </Tabs.Tab>
            </Tabs.List>
        </Tabs>
    );
}
