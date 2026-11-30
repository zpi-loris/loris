import { Badge, Button, Card, createTheme, Paper } from '@mantine/core';

export const theme = createTheme({
    primaryColor: 'dark',
    defaultRadius: 'md',
    fontFamily:
        'Inter, -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif',
    headings: { fontWeight: '700' },
    components: {
        Card: Card.extend({ defaultProps: { withBorder: true, padding: 'lg', radius: 'md' } }),
        Paper: Paper.extend({ defaultProps: { radius: 'md' } }),
        Button: Button.extend({ defaultProps: { radius: 'md' }, styles: { root: { cursor: 'pointer' } }, }),
        Badge: Badge.extend({ styles: { root: { textTransform: 'none' } } }),
    },
});
