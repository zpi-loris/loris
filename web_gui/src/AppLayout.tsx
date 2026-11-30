import { Link, Outlet, useLocation } from 'react-router';
import { AppShell, Container, Group, UnstyledButton } from "@mantine/core";
import { Logo } from "./components/Logo.tsx";

interface NavItem {
    to: string;
    label: string;
    match: string[];
}

export function AppLayout() {
    const { pathname } = useLocation();

    const items: NavItem[] = [
        { to: '/dashboard', label: 'Dashboard', match: ['/dashboard'] },
        { to: '/devices/active', label: 'Active Devices', match: ['/devices/active'] },
        { to: '/devices/pending', label: 'Pending Devices', match: ['/devices/pending', '/devices/ignored'] },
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