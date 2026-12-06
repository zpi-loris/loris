import { Link, Outlet, useLocation, useNavigate } from 'react-router';
import { AppShell, Avatar, Badge, Container, Group, Menu, Text, UnstyledButton } from "@mantine/core";
import { Logo } from "./components/Logo.tsx";
import { IconLogout, IconSettings } from "@tabler/icons-react";
import { useAuth, useCurrentUser } from "./auth/useAuth.ts";

interface NavItem {
    to: string;
    label: string;
    match: string[];
}

export function AppLayout() {
    const { pathname } = useLocation();
    const user = useCurrentUser();
    const navigate = useNavigate();
    const { logout } = useAuth();

    const items: NavItem[] = [
        { to: '/dashboard', label: 'Dashboard', match: ['/dashboard'] },
        { to: '/devices/active', label: 'Active Devices', match: ['/devices/active'] },
        { to: '/devices/pending', label: 'Pending Devices', match: ['/devices/pending', '/devices/ignored'] },
        { to: '/automations', label: 'Automations', match: ['/automations'] },
    ];

    const isActive = (item: NavItem) =>
        item.match.some((m) => pathname === m);

    return (
        <AppShell header={{ height: 72 }} padding="xl">
            <AppShell.Header px="xl">
                <Group h="100%" justify="space-between" wrap="nowrap">
                    <UnstyledButton component={Link} to="/dashboard">
                        <Logo />
                    </UnstyledButton>
                    <Group gap="xl" wrap="nowrap">
                        <nav>
                            <Group gap="lg" wrap="nowrap">
                                {items.map((item) => (
                                    <Link
                                        key={item.to}
                                        to={item.to}
                                        className="nav-link"
                                        data-active={isActive(item) || undefined}
                                    >
                                        {item.label}
                                    </Link>
                                ))}
                            </Group>
                        </nav>

                        <Menu position="bottom-end" width={220} shadow="md">
                            <Menu.Target>
                                <UnstyledButton style={{ cursor: 'pointer' }} aria-label="Account menu">
                                    <Avatar radius="xl" color="dark">
                                        {user.username.slice(0, 2).toUpperCase()}
                                    </Avatar>
                                </UnstyledButton>
                            </Menu.Target>
                            <Menu.Dropdown>
                                <Menu.Label>
                                    <Group justify="space-between" wrap="nowrap">
                                        <Text size="sm" fw={600} truncate>
                                            {user.username}
                                        </Text>
                                        <Badge size="sm" variant="light" color={user.role === 'admin' ? 'grape' : 'gray'}>
                                            {user.role}
                                        </Badge>
                                    </Group>
                                </Menu.Label>
                                <Menu.Item style={{ cursor: 'pointer' }} leftSection={<IconSettings size={16} />} onClick={() => navigate('/settings')}>
                                    User settings
                                </Menu.Item>
                                <Menu.Item color="red" leftSection={<IconLogout size={16} />} style={{ cursor: 'pointer' }} onClick={logout}>
                                    Log out
                                </Menu.Item>
                            </Menu.Dropdown>
                        </Menu>
                    </Group>
                </Group>
            </AppShell.Header>
            <AppShell.Main>
                <Container size="lg" py="md">
                    <Outlet />
                </Container>
            </AppShell.Main>
        </AppShell>
    );
}