import { ActionIcon, Badge, Button, Group, Table, Text, Title } from "@mantine/core";
import { modals } from "@mantine/modals";
import { notifications } from "@mantine/notifications";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { IconTrash } from "@tabler/icons-react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { api, Connection, statusKey, transportKey } from "../api/client";

const statusColor = (s: number) =>
  ({ 0: "gray", 1: "green", 2: "yellow", 3: "red", 4: "red" } as Record<number, string>)[s] ?? "gray";

export default function ConnectionsPage() {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const list = useQuery({
    queryKey: ["connections"],
    queryFn: async () => (await api.get<Connection[]>("/api/connections")).data
  });

  const del = useMutation({
    mutationFn: async (id: string) => api.delete(`/api/connections/${id}`),
    onSuccess: () => {
      notifications.show({ message: t("connections.deletedMessage") });
      qc.invalidateQueries({ queryKey: ["connections"] });
    }
  });

  const confirmDelete = (c: Connection) => modals.openConfirmModal({
    title: t("connections.deleteConfirmTitle", { name: c.name }),
    children: <Text size="sm">{t("connections.deleteConfirmBody")}</Text>,
    labels: { confirm: t("common.delete"), cancel: t("common.cancel") },
    confirmProps: { color: "red" },
    onConfirm: () => del.mutate(c.id)
  });

  return (
    <>
      <Group justify="space-between" mb="md">
        <Title order={2}>{t("connections.title")}</Title>
        <Button component={Link} to="/connections/new">{t("connections.newButton")}</Button>
      </Group>

      <Table striped withTableBorder highlightOnHover>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>{t("connections.columns.name")}</Table.Th>
            <Table.Th>{t("connections.columns.source")}</Table.Th>
            <Table.Th>{t("connections.columns.target")}</Table.Th>
            <Table.Th>{t("connections.columns.flows")}</Table.Th>
            <Table.Th>{t("connections.columns.status")}</Table.Th>
            <Table.Th></Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {list.data?.map((c) => (
            <Table.Tr key={c.id}>
              <Table.Td>
                <Link to={`/connections/${c.id}`}>{c.name}</Link>
              </Table.Td>
              <Table.Td>
                {c.sourceApplicationSystemName} · {t(transportKey(c.sourceTransport))}
              </Table.Td>
              <Table.Td>
                {c.targetApplicationSystemName} · {t(transportKey(c.targetTransport))}
              </Table.Td>
              <Table.Td>{c.flowCount}</Table.Td>
              <Table.Td>
                <Badge color={statusColor(c.status)}>{t(statusKey(c.status))}</Badge>
              </Table.Td>
              <Table.Td>
                <ActionIcon variant="subtle" color="red" onClick={() => confirmDelete(c)} title={t("common.delete")}>
                  <IconTrash size={16} />
                </ActionIcon>
              </Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
    </>
  );
}
