import {
  ActionIcon, Alert, Badge, Button, Code, CopyButton, Group, Modal, Select, Stack,
  Switch, Table, Text, TextInput, Textarea, Title
} from "@mantine/core";
import { useForm } from "@mantine/form";
import { useDisclosure } from "@mantine/hooks";
import { modals } from "@mantine/modals";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useState } from "react";
import { notifications } from "@mantine/notifications";
import { IconCopy, IconCheck, IconPencil, IconTrash, IconRefresh } from "@tabler/icons-react";
import { useTranslation } from "react-i18next";
import { api, ApplicationSystem, Municipality } from "../api/client";
import { useAuth } from "../auth/AuthContext";

type ApiClient = {
  id: string; municipalityId: string; applicationSystemId?: string;
  clientId: string; displayName: string; allowedScopes?: string;
  isActive: boolean; lastUsedAt?: string; createdAt: string;
};

type ClientWithSecret = { client: ApiClient; clientSecret: string };

type CreateValues = {
  municipalityId: string; applicationSystemId: string; displayName: string;
  allowedScopes: string; clientId: string;
};
type EditValues = {
  displayName: string; applicationSystemId: string; allowedScopes: string; isActive: boolean;
};

export default function ApiClientsPage() {
  const { t } = useTranslation();
  const auth = useAuth();
  const qc = useQueryClient();
  const [createOpened, { open: openCreate, close: closeCreate }] = useDisclosure(false);
  const [editOpened, { open: openEdit, close: closeEdit }] = useDisclosure(false);
  const [secret, setSecret] = useState<ClientWithSecret | null>(null);
  const [editing, setEditing] = useState<ApiClient | null>(null);

  const municipalities = useQuery({
    queryKey: ["municipalities"],
    queryFn: async () => (await api.get<Municipality[]>("/api/municipalities")).data
  });
  const systems = useQuery({
    queryKey: ["application-systems"],
    queryFn: async () => (await api.get<ApplicationSystem[]>("/api/application-systems")).data
  });
  const clients = useQuery({
    queryKey: ["api-clients"],
    queryFn: async () => (await api.get<ApiClient[]>("/api/api-clients")).data
  });

  const createForm = useForm<CreateValues>({
    initialValues: { municipalityId: "", applicationSystemId: "", displayName: "", allowedScopes: "api", clientId: "" }
  });

  // For non-admin users the municipality list is already restricted to their
  // own tenant; prefill + lock to save a click.
  useEffect(() => {
    if (!auth.isSystemAdmin && municipalities.data?.length === 1 && !createForm.values.municipalityId) {
      createForm.setFieldValue("municipalityId", municipalities.data[0].id);
    }
  }, [auth.isSystemAdmin, municipalities.data]);
  const editForm = useForm<EditValues>({
    initialValues: { displayName: "", applicationSystemId: "", allowedScopes: "", isActive: true }
  });

  const create = useMutation({
    mutationFn: async (v: CreateValues) =>
      (await api.post<ClientWithSecret>("/api/api-clients", {
        ...v,
        applicationSystemId: v.applicationSystemId || null,
        clientId: v.clientId || null
      })).data,
    onSuccess: (r) => {
      notifications.show({ message: t("apiClients.createdMessage") });
      qc.invalidateQueries({ queryKey: ["api-clients"] });
      setSecret(r);
      createForm.reset();
      closeCreate();
    }
  });

  const update = useMutation({
    mutationFn: async ({ id, v }: { id: string; v: EditValues }) =>
      (await api.put<ApiClient>(`/api/api-clients/${id}`, {
        ...v,
        applicationSystemId: v.applicationSystemId || null
      })).data,
    onSuccess: () => {
      notifications.show({ message: t("apiClients.updatedMessage") });
      qc.invalidateQueries({ queryKey: ["api-clients"] });
      setEditing(null);
      closeEdit();
    }
  });

  const rotate = useMutation({
    mutationFn: async (id: string) =>
      (await api.post<ClientWithSecret>(`/api/api-clients/${id}/rotate-secret`)).data,
    onSuccess: (r) => {
      notifications.show({ message: t("apiClients.rotatedMessage") });
      qc.invalidateQueries({ queryKey: ["api-clients"] });
      setSecret(r);
    }
  });

  const del = useMutation({
    mutationFn: async (id: string) => api.delete(`/api/api-clients/${id}`),
    onSuccess: () => {
      notifications.show({ message: t("apiClients.deletedMessage") });
      qc.invalidateQueries({ queryKey: ["api-clients"] });
    }
  });

  const startEdit = (c: ApiClient) => {
    setEditing(c);
    editForm.setValues({
      displayName: c.displayName,
      applicationSystemId: c.applicationSystemId ?? "",
      allowedScopes: c.allowedScopes ?? "",
      isActive: c.isActive
    });
    openEdit();
  };

  const confirmDelete = (c: ApiClient) => modals.openConfirmModal({
    title: t("apiClients.deleteConfirmTitle", { name: c.displayName }),
    children: <Text size="sm">{t("apiClients.deleteConfirmBody")}</Text>,
    labels: { confirm: t("common.delete"), cancel: t("common.cancel") },
    confirmProps: { color: "red" },
    onConfirm: () => del.mutate(c.id)
  });

  const munOpts = municipalities.data?.map((m) => ({ value: m.id, label: m.name })) ?? [];
  const sysOpts = systems.data?.map((s) => ({ value: s.id, label: s.name })) ?? [];
  const munName = (id: string) => municipalities.data?.find((m) => m.id === id)?.name ?? id.slice(0, 8);
  const sysName = (id?: string) => id ? (systems.data?.find((s) => s.id === id)?.name ?? "?") : "—";

  return (
    <>
      <Group justify="space-between" mb="md">
        <Title order={2}>{t("apiClients.title")}</Title>
        <Button onClick={openCreate}>{t("apiClients.newButton")}</Button>
      </Group>

      <Table striped withTableBorder>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>{t("apiClients.columns.displayName")}</Table.Th>
            <Table.Th>{t("apiClients.columns.clientId")}</Table.Th>
            <Table.Th>{t("apiClients.columns.municipality")}</Table.Th>
            <Table.Th>{t("apiClients.columns.applicationSystem")}</Table.Th>
            <Table.Th>{t("apiClients.columns.lastUsed")}</Table.Th>
            <Table.Th>{t("apiClients.columns.status")}</Table.Th>
            <Table.Th></Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {clients.data?.map((c) => (
            <Table.Tr key={c.id}>
              <Table.Td>{c.displayName}</Table.Td>
              <Table.Td><Code>{c.clientId}</Code></Table.Td>
              <Table.Td>{munName(c.municipalityId)}</Table.Td>
              <Table.Td>{sysName(c.applicationSystemId)}</Table.Td>
              <Table.Td>{c.lastUsedAt ? new Date(c.lastUsedAt).toLocaleString() : t("common.never")}</Table.Td>
              <Table.Td><Badge color={c.isActive ? "green" : "gray"}>{c.isActive ? t("common.active") : t("common.disabled")}</Badge></Table.Td>
              <Table.Td>
                <Group gap={4}>
                  <ActionIcon variant="subtle" onClick={() => startEdit(c)} title={t("common.edit")}>
                    <IconPencil size={16} />
                  </ActionIcon>
                  <ActionIcon variant="subtle" onClick={() => rotate.mutate(c.id)} title={t("common.rotate")}>
                    <IconRefresh size={16} />
                  </ActionIcon>
                  <ActionIcon variant="subtle" color="red" onClick={() => confirmDelete(c)} title={t("common.delete")}>
                    <IconTrash size={16} />
                  </ActionIcon>
                </Group>
              </Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>

      <Modal opened={createOpened} onClose={closeCreate} title={t("apiClients.newTitle")} size="lg">
        <form onSubmit={createForm.onSubmit((v) => create.mutate(v))}>
          <Stack>
            <Select
              label={t("apiClients.fields.municipality")}
              required
              data={munOpts}
              disabled={!auth.isSystemAdmin}
              {...createForm.getInputProps("municipalityId")}
            />
            <Select label={t("apiClients.fields.applicationSystem")} data={sysOpts} clearable {...createForm.getInputProps("applicationSystemId")} />
            <TextInput label={t("apiClients.fields.displayName")} required {...createForm.getInputProps("displayName")} />
            <TextInput label={t("apiClients.fields.allowedScopes")} placeholder="api" {...createForm.getInputProps("allowedScopes")} />
            <TextInput label={t("apiClients.fields.clientId")} {...createForm.getInputProps("clientId")} />
            <Button type="submit" loading={create.isPending}>{t("common.create")}</Button>
          </Stack>
        </form>
      </Modal>

      <Modal opened={editOpened} onClose={() => { setEditing(null); closeEdit(); }}
             title={editing ? t("apiClients.editTitle", { clientId: editing.clientId }) : t("common.edit")} size="lg">
        {editing && (
          <form onSubmit={editForm.onSubmit((v) => update.mutate({ id: editing.id, v }))}>
            <Stack>
              <TextInput label={t("apiClients.fields.displayName")} required {...editForm.getInputProps("displayName")} />
              <Select label={t("apiClients.fields.applicationSystem")} data={sysOpts} clearable {...editForm.getInputProps("applicationSystemId")} />
              <TextInput label={t("apiClients.fields.allowedScopes")} {...editForm.getInputProps("allowedScopes")} />
              <Switch label={t("apiClients.fields.active")} {...editForm.getInputProps("isActive", { type: "checkbox" })} />
              <Button type="submit" loading={update.isPending}>{t("common.save")}</Button>
            </Stack>
          </form>
        )}
      </Modal>

      <Modal opened={!!secret} onClose={() => setSecret(null)} title={t("apiClients.secretModalTitle")} size="lg">
        {secret && (
          <Stack>
            <Alert color="yellow">{t("apiClients.secretAlert")}</Alert>
            <TextInput label={t("apiClients.columns.clientId")} value={secret.client.clientId} readOnly />
            <Textarea label={t("apiClients.secretField")} value={secret.clientSecret} readOnly autosize />
            <CopyButton value={secret.clientSecret}>
              {({ copied, copy }) => (
                <Button leftSection={copied ? <IconCheck size={16} /> : <IconCopy size={16} />} onClick={copy}>
                  {copied ? t("common.copied") : t("apiClients.copyButton")}
                </Button>
              )}
            </CopyButton>
          </Stack>
        )}
      </Modal>
    </>
  );
}
