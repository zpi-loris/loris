import {NavLink, Outlet} from 'react-router';

export function AppLayout() {
    return (
        <>
            <nav style={{display: 'flex', gap: 16, padding: 16}}>
                <NavLink to="/dashboard">Dashboard</NavLink>
                <NavLink to="/devices/pending">Pending Devices</NavLink>
            </nav>
            <main style={{padding: 16}}>
                <Outlet/>
            </main>
        </>
    );
}