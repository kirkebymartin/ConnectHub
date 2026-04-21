import { ActionIcon, Badge, Button, Group, Modal, Select, Stack, Table, Text, TextInput, Textarea, Title } from "@mantine/core";
import { useForm } from "@mantine/form";
import { useDisclosure } from "@mantine/hooks";
import { modals } from "@mantine/modals";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { notifications } from "@mantine/notifications";
import { useTranslation } from "react-i18next";
import { IconPencil, IconTrash } from "@tabler/icons-react";
import { useState } from "react";
import { api, ApplicationSystem, authKey, transportKey } from "../api/client";

type FormValues = {
  name: string;
  description: string;
  vendor: string;
  defaultTransport: string;
  defaultAuthMethod: string;
  defaultBaseUrl: string;
};

export default function ApplicationSystemsPage() {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [opened, { open, close }] = useDisclosure(false);
  const [editing, setEditing] = useState<ApplicationSystem | null>(null);

  const transportOptions = [
    { value: "1", label: t("transport.1") },
    { value: "2", label: t("transport.2") },
    { value: "3", label: t("transport.3") },
    { value: "4", label: t("transport.4") }
  ];
  const authOptions = [
    { value: "0", label: t("auth.0") },
    { value: "1", label: t("auth.1") },
    { value: "2", label: t("auth.2") },
    { value: "3", label: t("auth.3") },
    { value: "4", label: t("auth.4") },
    { value: "5", label: t("auth.5") }
  ];

  const form = useForm<FormValues>({
    initialValues: { name: "", description: "", vendor: "", defaultTransport: "1", defaultAuthMethod: "0", defaultBaseUrl: "" }
  });

  const list = useQuery({
    queryKey: ["application-systems"],
    queryFn: async () => (await api.get<ApplicationSystem[]>("/api/application-systems")).data
  });

  const save = useMutation({
    mutationFn: async (v: FormValues) => {
      const payload = {
        ...v,
        defaultTransport: Number(v.defaultTransport),
        defaultAuthMethod: Number(v.defaultAuthMethod)
      };
      return editing
        ? (await api.put<ApplicationSystem>(`/api/application-systems/${editing.id}`, payload)).data
        : (await api.post<ApplicationSystem>("/api/application-systems", payload)).data;
    },
    onSuccess: () => {
      notifications.show({ message: editing ? t("common.updatedMessage") : t("common.createdMessage") });
      qc.invalidateQueries({ queryKey: ["application-systems"] });
      closeAndReset();
    },
    onError: (e: any) =>
      notifications.show({ color: "red", message: e?.response?.data?.title ?? e?.response?.data?.detail ?? t("common.failed") })
  });

  const del = useMutation({
    mutationFn: async (id: string) => api.delete(`/api/application-systems/${id}`),
    onSuccess: () => {
      notifications.show({ message: t("common.deletedMessage") });
      qc.invalidateQueries({ queryKey: ["application-systems"] });
    },
    onError: (e: any) =>
      notifications.show({ color: "red", message: e?.response?.data?.detail ?? t("applicationSystems.deleteFailed") })
  });

  const closeAndReset = () => { setEditing(null); form.reset(); close(); };

  const startEdit = (a: ApplicationSystem) => {
    setEditing(a);
    form.setValues({
      name: a.name,
      description: a.description ?? "",
      vendor: a.vendor ?? "",
      defaultTransport: String(a.defaultTransport),
      defaultAuthMethod: String(a.defaultAuthMethod),
      defaultBaseUrl: a.defaultBaseUrl ?? ""
    });
    open();
  };

  const confirmDelete = (a: ApplicationSystem) => modals.openConfirmModal({
    title: t("applicationSystems.deleteConfirmTitle", { name: a.name }),
    children: <Text size="sm">{t("applicationSystems.deleteConfirmBody")}</Text>,
    labels: { confirm: t("common.delete"), cancel: t("common.cancel") },
    confirmProps: { color: "red" },
    onConfirm: () => del.mutate(a.id)
  });

  return (
    <>
      <Group justify="space-between" mb="md">
        <Title order={2}>{t("applicationSystems.title")}</Title>
        <Button onClick={() => { setEditing(null); form.reset(); open(); }}>{t("applicationSystems.addButton")}</Button>
      </Group>

      <Table striped withTableBorder>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>{t("applicationSystems.columns.name")}</Table.Th>
            <Table.Th>{t("applicationSystems.columns.vendor")}</Table.Th>
            <Table.Th>{t("applicationSystems.columns.transport")}</Table.Th>
            <Table.Th>{t("applicationSystems.columns.auth")}</Table.Th>
            <Table.Th>{t("applicationSystems.columns.origin")}</Table.Th>
            <Table.Th></Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {list.data?.map((a) => (
            <Table.Tr key={a.id}>
              <Table.Td>{a.name}</Table.Td>
              <Table.Td>{a.vendor ?? "—"}</Table.Td>
              <Table.Td>{t(transportKey(a.defaultTransport))}</Table.Td>
              <Table.Td>{t(authKey(a.defaultAuthMethod))}</Table.Td>
              <Table.Td>
                <Badge color={a.isSystemDefined ? "blue" : "gray"}>
                  {a.isSystemDefined ? t("applicationSystems.origin.builtIn") : t("applicationSystems.origin.custom")}
                </Badge>
              </Table.Td>
              <Table.Td>
                <Group gap={4}>
                  <ActionIcon variant="subtle" onClick={() => startEdit(a)} title={t("common.edit")}>
                    <IconPencil size={16} />
                  </ActionIcon>
                  <ActionIcon
                    variant="subtle"
                    color="red"
                    disabled={a.isSystemDefined}
                    onClick={() => confirmDelete(a)}
                    title={t("common.delete")}
                  >
                    <IconTrash size={16} />
                  </ActionIcon>
                </Group>
              </Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>

      <Modal opened={opened} onClose={closeAndReset}
             title={editing ? t("applicationSystems.modalTitleEdit", { name: editing.name }) : t("applicationSystems.modalTitleNew")}
             size="lg">
        <form onSubmit={form.onSubmit((v) => save.mutate(v))}>
          <Stack>
            <TextInput label={t("applicationSystems.fields.name")} required {...form.getInputProps("name")} />
            <TextInput label={t("applicationSystems.fields.vendor")} {...form.getInputProps("vendor")} />
            <Textarea label={t("applicationSystems.fields.description")} {...form.getInputProps("description")} />
            <Select label={t("applicationSystems.fields.defaultTransport")} data={transportOptions} {...form.getInputProps("defaultTransport")} />
            <Select label={t("applicationSystems.fields.defaultAuth")} data={authOptions} {...form.getInputProps("defaultAuthMethod")} />
            <TextInput label={t("applicationSystems.fields.defaultBaseUrl")} placeholder="https://…" {...form.getInputProps("defaultBaseUrl")} />
            <Button type="submit" loading={save.isPending}>{editing ? t("common.save") : t("common.create")}</Button>
          </Stack>
        </form>
      </Modal>
    </>
  );
}
