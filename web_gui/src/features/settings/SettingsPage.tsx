import { Stack, Tabs } from '@mantine/core';
import { IconUser, IconUsers } from '@tabler/icons-react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../auth/useAuth';
import { PageHeader } from '../../components/PageHeader';
import { AccountSettings } from "./AccountSettings.tsx";
import { UsersAdmin } from "./UsersAdmin.tsx";

type Tab = 'account' | 'users';
const TAB_PATHS: Record<Tab, string> = { account: '/settings', users: '/settings/users' };

export function SettingsPage({ tab }: { tab: Tab }) {
    const { isAdmin } = useAuth();
    const navigate = useNavigate();

    return (
        <Stack gap="lg">
            <PageHeader
                title="User Settings"
                description={isAdmin ? 'Manage your account and the users of the system.' : 'Manage your account.'}
            />

            {isAdmin && (
                <Tabs value={tab} onChange={(value) => value && navigate(TAB_PATHS[value as Tab])}>
                    <Tabs.List>
                        <Tabs.Tab value="account" leftSection={<IconUser size={16} />} style={{ cursor: 'pointer' }}>
                            My Account
                        </Tabs.Tab>
                        <Tabs.Tab value="users" leftSection={<IconUsers size={16} />} style={{ cursor: 'pointer' }}>
                            Users
                        </Tabs.Tab>
                    </Tabs.List>
                </Tabs>
            )}

            {tab === 'users' && isAdmin ? <UsersAdmin /> : <AccountSettings />}
        </Stack>
    );
}