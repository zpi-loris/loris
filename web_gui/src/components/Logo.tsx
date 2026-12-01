import { Group, Image, Text } from '@mantine/core';

const LOGO_URL = '/loris_logo.png';

export function Logo() {
    return (
        <Group gap="sm" wrap="nowrap">
            <Image src={LOGO_URL} alt="" w={32} h={32} fit="contain" />
            <Text fw={700} fz={22} lh={1}>
                loris
            </Text>
        </Group>
    );
}