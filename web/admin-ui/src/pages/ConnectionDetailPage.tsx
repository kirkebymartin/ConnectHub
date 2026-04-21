import {
  ActionIcon, Badge, Button, Card, Group, Modal, NumberInput, PasswordInput, Select, Stack, Switch,
  Table, Tabs, Text, TextInput, Textarea, Title
} from "@mantine/core";
import { useForm } from "@mantine/form";
import { useDisclosure } from "@mantine/hooks";
import { modals } from "@mantine/modals";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate, useParams } from "react-router-dom";
import { notifications } from "@mantine/notifications";
import { useTranslation } from "react-i18next";
import { IconPencil, IconTrash } from "@tabler/icons-react";
import { useState } from "react";
import { api, ApiClientSummary, ApplicationSystem, Connection, PricingPlan, statusKey, transportKey } from "../api/client";

type Flow = {
  id: string; connectionId: string; name: string;
  sourcePath: string; sourceMethod: string;
  targetPath: string; targetMethod: string;
  transformJson?: string; isEnabled: boolean;
};

type Transfer = {
  id: string; direction: number; status: number; httpStatusCode?: number;
  sourcePath?: string; targetPath?: string; durationMs: number;
  correlationId: string; createdAt: string; errorMessage?: string;
};

type FlowFormValues = {
  name: string; sourcePath: string; sourceMethod: string;
  targetPath: string; targetMethod: string;
  transformJson: string; isEnabled: boolean;
};

const statusColor = (s: number) =>
  ({ 0: "gray", 1: "green", 2: "yellow", 3: "red", 4: "red" } as Record<number, string>)[s] ?? "gray";

export default function ConnectionDetailPage() {
  const { t } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const qc = useQueryClient();
  const nav = useNavigate();
  const [flowOpened, { open: openFlow, close: closeFlow }] = useDisclosure(false);
  const [connOpened, { open: openConn, close: closeConn }] = useDisclosure(false);
  const [editingFlow, setEditingFlow] = useState<Flow | null>(null);

  const sourceTransportOptions = [
    { value: "1", label: t("transport.1") },
    { value: "2", label: t("transport.2") }
  ];
  const targetTransportOptions = [
    { value: "1", label: t("transport.1") },
    { value: "3", label: t("transport.3") },
    { value: "4", label: t("transport.4") }
  ];

  const connection = useQuery({
    queryKey: ["connection", id],
    queryFn: async () => (await api.get<Connection>(`/api/connections/${id}`)).data,
    enabled: !!id
  });
  const flows = useQuery({
    queryKey: ["connection-flows", id],
    queryFn: async () => (await api.get<Flow[]>(`/api/connections/${id}/flows`)).data,
    enabled: !!id
  });
  const transfers = useQuery({
    queryKey: ["connection-transfers", id],
    queryFn: async () => (await api.get<Transfer[]>(`/api/connections/${id}/transfers`)).data,
    enabled: !!id
  });
  const systems = useQuery({
    queryKey: ["application-systems"],
    queryFn: async () => (await api.get<ApplicationSystem[]>("/api/application-systems")).data
  });
  const allClients = useQuery({
    queryKey: ["api-clients"],
    queryFn: async () => (await api.get<ApiClientSummary[]>("/api/api-clients")).data
  });
  const plans = useQuery({
    queryKey: ["pricing-plans"],
    queryFn: async () => (await api.get<PricingPlan[]>("/api/pricing-plans")).data
  });

  const activate = useMutation({
    mutationFn: async () => api.post(`/api/connections/${id}/activate`),
    onSuccess: () => {
      notifications.show({ message: t("connections.activatedMessage") });
      qc.invalidateQueries({ queryKey: ["connection", id] });
    }
  });

  const connForm = useForm({
    initialValues: {
      name: "", description: "",
      sourceApplicationSystemId: "", sourceTransport: "2", sourceApiClientId: "",
      targetApplicationSystemId: "", targetTransport: "1",
      targetBaseUrl: "", targetApiClientId: "", targetTokenUrl: "",
      pricingPlanId: "", billingPeriod: "1",
      sftpHost: "", sftpPort: 22, sftpPath: "/",
      sftpUsername: "", sftpPassword: "", sftpPrivateKey: ""
    }
  });

  const saveConn = useMutation({
    mutationFn: async (v: typeof connForm.values) => {
      const isSftp = Number(v.targetTransport) === 4;
      return (await api.put<Connection>(`/api/connections/${id}`, {
        ...v,
        sourceTransport: Number(v.sourceTransport),
        targetTransport: Number(v.targetTransport),
        sourceApiClientId: v.sourceApiClientId || null,
        // For SFTP targets these three fields don't apply — clear them on the server.
        targetBaseUrl: isSftp ? null : (v.targetBaseUrl || null),
        targetApiClientId: isSftp ? null : (v.targetApiClientId || null),
        targetTokenUrl: isSftp ? null : (v.targetTokenUrl || null),
        pricingPlanId: v.pricingPlanId || null,
        billingPeriod: Number(v.billingPeriod),
        targetSftp: isSftp ? {
          host: v.sftpHost || null,
          port: v.sftpPort || 22,
          path: v.sftpPath || null,
          username: v.sftpUsername || null,
          // Blank = leave current value on the server
          password: v.sftpPassword || null,
          privateKey: v.sftpPrivateKey || null
        } : null
      })).data;
    },
    onSuccess: () => {
      notifications.show({ message: t("connections.updatedMessage") });
      qc.invalidateQueries({ queryKey: ["connection", id] });
      closeConn();
    },
    onError: (e: any) =>
      notifications.show({ color: "red", message: e?.response?.data?.title ?? t("connections.updateFailed") })
  });

  const delConn = useMutation({
    mutationFn: async () => api.delete(`/api/connections/${id}`),
    onSuccess: () => {
      notifications.show({ message: t("connections.deletedMessage") });
      qc.invalidateQueries({ queryKey: ["connections"] });
      nav("/connections");
    }
  });

  const startEditConn = () => {
    if (!connection.data) return;
    const c = connection.data;
    connForm.setValues({
      name: c.name,
      description: c.description ?? "",
      sourceApplicationSystemId: c.sourceApplicationSystemId,
      sourceTransport: String(c.sourceTransport),
      sourceApiClientId: c.sourceApiClientId ?? "",
      targetApplicationSystemId: c.targetApplicationSystemId,
      targetTransport: String(c.targetTransport),
      targetBaseUrl: c.targetBaseUrl ?? "",
      targetApiClientId: c.targetApiClientId ?? "",
      targetTokenUrl: c.targetTokenUrl ?? "",
      pricingPlanId: c.pricingPlanId ?? "",
      billingPeriod: String(c.billingPeriod ?? 1),
      sftpHost: c.targetSftp?.host ?? "",
      sftpPort: c.targetSftp?.port ?? 22,
      sftpPath: c.targetSftp?.path ?? "/",
      sftpUsername: c.targetSftp?.username ?? "",
      sftpPassword: "",
      sftpPrivateKey: ""
    });
    openConn();
  };

  const confirmDeleteConn = () => modals.openConfirmModal({
    title: t("connections.deleteConfirmTitle", { name: connection.data?.name }),
    children: <Text size="sm">{t("connections.deleteConfirmBody")}</Text>,
    labels: { confirm: t("common.delete"), cancel: t("common.cancel") },
    confirmProps: { color: "red" },
    onConfirm: () => delConn.mutate()
  });

  const flowForm = useForm<FlowFormValues>({
    initialValues: {
      name: "", sourcePath: "/", sourceMethod: "POST",
      targetPath: "/", targetMethod: "POST",
      transformJson: "", isEnabled: true
    }
  });

  const saveFlow = useMutation({
    mutationFn: async (v: FlowFormValues) => {
      const payload = { ...v, connectionId: id };
      return editingFlow
        ? (await api.put<Flow>(`/api/connections/${id}/flows/${editingFlow.id}`, payload)).data
        : (await api.post<Flow>(`/api/connections/${id}/flows`, payload)).data;
    },
    onSuccess: () => {
      notifications.show({ message: editingFlow ? t("flows.updatedMessage") : t("flows.addedMessage") });
      qc.invalidateQueries({ queryKey: ["connection-flows", id] });
      qc.invalidateQueries({ queryKey: ["connection", id] });
      setEditingFlow(null);
      flowForm.reset();
      closeFlow();
    }
  });

  const delFlow = useMutation({
    mutationFn: async (flowId: string) => api.delete(`/api/connections/${id}/flows/${flowId}`),
    onSuccess: () => {
      notifications.show({ message: t("flows.deletedMessage") });
      qc.invalidateQueries({ queryKey: ["connection-flows", id] });
      qc.invalidateQueries({ queryKey: ["connection", id] });
    }
  });

  const startEditFlow = (f: Flow) => {
    setEditingFlow(f);
    flowForm.setValues({
      name: f.name,
      sourcePath: f.sourcePath,
      sourceMethod: f.sourceMethod,
      targetPath: f.targetPath,
      targetMethod: f.targetMethod,
      transformJson: f.transformJson ?? "",
      isEnabled: f.isEnabled
    });
    openFlow();
  };

  const startNewFlow = () => {
    setEditingFlow(null);
    flowForm.reset();
    openFlow();
  };

  const confirmDeleteFlow = (f: Flow) => modals.openConfirmModal({
    title: t("flows.deleteConfirmTitle", { name: f.name }),
    labels: { confirm: t("common.delete"), cancel: t("common.cancel") },
    confirmProps: { color: "red" },
    onConfirm: () => delFlow.mutate(f.id)
  });

  if (connection.isLoading) return <Text>{t("common.loading")}</Text>;
  const c = connection.data;
  if (!c) return <Text>{t("common.notFound")}</Text>;

  const sysOptions = systems.data?.map((s) => ({ value: s.id, label: s.name })) ?? [];
  const clientsForMun = allClients.data?.filter(
    (cl) => cl.isActive && cl.municipalityId === c.municipalityId
  ) ?? [];
  const clientOptionsFor = (systemId: string) =>
    clientsForMun
      .filter((cl) => !systemId || !cl.applicationSystemId || cl.applicationSystemId === systemId)
      .map((cl) => ({ value: cl.id, label: `${cl.displayName} (${cl.clientId})` }));

  return (
    <>
      <Group justify="space-between" mb="md">
        <div>
          <Title order={2}>{c.name}</Title>
          <Text c="dimmed" size="sm">{c.description}</Text>
        </div>
        <Group>
          <Badge color={statusColor(c.status)} size="lg">{t(statusKey(c.status))}</Badge>
          {c.status !== 1 && (
            <Button onClick={() => activate.mutate()} loading={activate.isPending}>{t("connections.activate")}</Button>
          )}
          <Button variant="light" leftSection={<IconPencil size={16} />} onClick={startEditConn}>{t("common.edit")}</Button>
          <Button variant="light" color="red" leftSection={<IconTrash size={16} />} onClick={confirmDeleteConn}>{t("common.delete")}</Button>
        </Group>
      </Group>

      <Card withBorder mb="md">
        <Group grow align="flex-start">
          <div>
            <Text fw={600} size="sm">{t("connections.cardSource")}</Text>
            <Text>{c.sourceApplicationSystemName}</Text>
            <Text c="dimmed" size="sm">{t(transportKey(c.sourceTransport))}</Text>
            {c.sourceApiClientName && <Text c="dimmed" size="xs">{t("connections.cardClient", { name: c.sourceApiClientName })}</Text>}
          </div>
          <div>
            <Text fw={600} size="sm">{t("connections.cardTarget")}</Text>
            <Text>{c.targetApplicationSystemName}</Text>
            <Text c="dimmed" size="sm">{t(transportKey(c.targetTransport))}</Text>
            {c.targetBaseUrl && <Text c="dimmed" size="xs">{c.targetBaseUrl}</Text>}
            {c.targetApiClientName && <Text c="dimmed" size="xs">{t("connections.cardClient", { name: c.targetApiClientName })}</Text>}
            {c.targetTokenUrl && <Text c="dimmed" size="xs">JWT ← {c.targetTokenUrl}</Text>}
            {c.targetSftp?.host && (
              <Text c="dimmed" size="xs">
                SFTP: {c.targetSftp.username}@{c.targetSftp.host}:{c.targetSftp.port ?? 22}{c.targetSftp.path}
              </Text>
            )}
          </div>
          <div>
            <Text fw={600} size="sm">{t("connections.cardBroker")}</Text>
            <Text ff="monospace" size="sm">POST /api/broker/{c.id}/*</Text>
          </div>
        </Group>
      </Card>

      <Tabs defaultValue="flows">
        <Tabs.List>
          <Tabs.Tab value="flows">{t("flows.title")} ({flows.data?.length ?? 0})</Tabs.Tab>
          <Tabs.Tab value="transfers">{t("transfers.tabLabel")}</Tabs.Tab>
        </Tabs.List>

        <Tabs.Panel value="flows" pt="md">
          <Group justify="flex-end" mb="sm">
            <Button size="xs" onClick={startNewFlow}>{t("flows.addButton")}</Button>
          </Group>
          <Table striped withTableBorder>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>{t("flows.columns.name")}</Table.Th>
                <Table.Th>{t("flows.columns.source")}</Table.Th>
                <Table.Th>{t("flows.columns.target")}</Table.Th>
                <Table.Th>{t("flows.columns.enabled")}</Table.Th>
                <Table.Th></Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {flows.data?.map((f) => (
                <Table.Tr key={f.id}>
                  <Table.Td>{f.name}</Table.Td>
                  <Table.Td><Text ff="monospace" size="sm">{f.sourceMethod} {f.sourcePath}</Text></Table.Td>
                  <Table.Td><Text ff="monospace" size="sm">{f.targetMethod} {f.targetPath}</Text></Table.Td>
                  <Table.Td><Badge color={f.isEnabled ? "green" : "gray"}>{f.isEnabled ? t("common.on") : t("common.off")}</Badge></Table.Td>
                  <Table.Td>
                    <Group gap={4}>
                      <ActionIcon variant="subtle" onClick={() => startEditFlow(f)} title={t("common.edit")}>
                        <IconPencil size={16} />
                      </ActionIcon>
                      <ActionIcon variant="subtle" color="red" onClick={() => confirmDeleteFlow(f)} title={t("common.delete")}>
                        <IconTrash size={16} />
                      </ActionIcon>
                    </Group>
                  </Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Tabs.Panel>

        <Tabs.Panel value="transfers" pt="md">
          <Table striped withTableBorder>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>{t("transfers.columns.when")}</Table.Th>
                <Table.Th>{t("transfers.columns.path")}</Table.Th>
                <Table.Th>{t("transfers.columns.status")}</Table.Th>
                <Table.Th>{t("transfers.columns.http")}</Table.Th>
                <Table.Th>{t("transfers.columns.duration")}</Table.Th>
                <Table.Th>{t("transfers.columns.correlation")}</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {transfers.data?.map((r) => (
                <Table.Tr key={r.id}>
                  <Table.Td>{new Date(r.createdAt).toLocaleString()}</Table.Td>
                  <Table.Td><Text ff="monospace" size="sm">{r.sourcePath} → {r.targetPath}</Text></Table.Td>
                  <Table.Td><Badge color={statusColor(r.status)}>{t(statusKey(r.status))}</Badge></Table.Td>
                  <Table.Td>{r.httpStatusCode ?? "—"}</Table.Td>
                  <Table.Td>{r.durationMs} ms</Table.Td>
                  <Table.Td><Text ff="monospace" size="xs">{r.correlationId}</Text></Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Tabs.Panel>
      </Tabs>

      {/* Flow add/edit modal */}
      <Modal
        opened={flowOpened}
        onClose={() => { setEditingFlow(null); flowForm.reset(); closeFlow(); }}
        title={editingFlow ? t("flows.modalTitleEdit", { name: editingFlow.name }) : t("flows.modalTitleNew")}
        size="lg"
      >
        <form onSubmit={flowForm.onSubmit((v) => saveFlow.mutate(v))}>
          <Stack>
            <TextInput label={t("flows.fields.name")} required {...flowForm.getInputProps("name")} />
            <Group grow>
              <TextInput label={t("flows.fields.sourceMethod")} {...flowForm.getInputProps("sourceMethod")} />
              <TextInput label={t("flows.fields.sourcePath")} required {...flowForm.getInputProps("sourcePath")} />
            </Group>
            <Group grow>
              <TextInput label={t("flows.fields.targetMethod")} {...flowForm.getInputProps("targetMethod")} />
              <TextInput label={t("flows.fields.targetPath")} required {...flowForm.getInputProps("targetPath")} />
            </Group>
            <Textarea
              label={t("flows.fields.transform")}
              autosize
              minRows={3}
              {...flowForm.getInputProps("transformJson")}
            />
            <Switch label={t("flows.fields.enabled")} {...flowForm.getInputProps("isEnabled", { type: "checkbox" })} />
            <Button type="submit" loading={saveFlow.isPending}>{editingFlow ? t("common.save") : t("common.add")}</Button>
          </Stack>
        </form>
      </Modal>

      {/* Connection edit modal */}
      <Modal opened={connOpened} onClose={closeConn} title={t("connections.edit")} size="lg">
        <form onSubmit={connForm.onSubmit((v) => saveConn.mutate(v))}>
          <Stack>
            <TextInput label={t("connections.fields.name")} required {...connForm.getInputProps("name")} />
            <Textarea label={t("connections.fields.description")} {...connForm.getInputProps("description")} />
            <Group grow>
              <Select
                label={t("connections.fields.pricingPlan")}
                data={(plans.data ?? []).map((p) => ({
                  value: p.id,
                  label: `${p.name} (${p.monthlyPrice.toFixed(0)} ${p.currency}/mo)`
                }))}
                clearable
                {...connForm.getInputProps("pricingPlanId")}
              />
              <Select
                label={t("connections.fields.billingPeriod")}
                data={[
                  { value: "1", label: t("billing.period.1") },
                  { value: "2", label: t("billing.period.2") }
                ]}
                {...connForm.getInputProps("billingPeriod")}
              />
            </Group>
            <Group grow>
              <Select label={t("connections.fields.sourceSystem")} data={sysOptions} required {...connForm.getInputProps("sourceApplicationSystemId")} />
              <Select label={t("connections.fields.sourceTransport")} data={sourceTransportOptions} {...connForm.getInputProps("sourceTransport")} />
            </Group>
            <Select
              label={t("connections.fields.sourceApiClient")}
              description={t("connections.fields.sourceApiClientDesc")}
              data={clientOptionsFor(connForm.values.sourceApplicationSystemId)}
              clearable
              {...connForm.getInputProps("sourceApiClientId")}
            />
            <Group grow>
              <Select label={t("connections.fields.targetSystem")} data={sysOptions} required {...connForm.getInputProps("targetApplicationSystemId")} />
              <Select label={t("connections.fields.targetTransport")} data={targetTransportOptions} {...connForm.getInputProps("targetTransport")} />
            </Group>
            {connForm.values.targetTransport !== "4" && (
              <>
                <TextInput label={t("connections.fields.targetBaseUrl")} {...connForm.getInputProps("targetBaseUrl")} />
                <Select
                  label={t("connections.fields.targetApiClient")}
                  description={t("connections.fields.targetApiClientDesc")}
                  data={clientOptionsFor(connForm.values.targetApplicationSystemId)}
                  clearable
                  {...connForm.getInputProps("targetApiClientId")}
                />
                <TextInput
                  label={t("connections.fields.targetTokenUrl")}
                  description={t("connections.fields.targetTokenUrlDesc")}
                  placeholder="https://idp.example.com/oauth2/token"
                  {...connForm.getInputProps("targetTokenUrl")}
                />
              </>
            )}
            {connForm.values.targetTransport === "4" && (
              <>
                <Title order={5} mt="sm">{t("connections.sftpHeading")}</Title>
                <Group grow>
                  <TextInput label={t("connections.fields.sftpHost")} required {...connForm.getInputProps("sftpHost")} />
                  <NumberInput label={t("connections.fields.sftpPort")} min={1} max={65535} {...connForm.getInputProps("sftpPort")} />
                </Group>
                <TextInput label={t("connections.fields.sftpPath")} required {...connForm.getInputProps("sftpPath")} />
                <TextInput label={t("connections.fields.sftpUsername")} required {...connForm.getInputProps("sftpUsername")} />
                <PasswordInput
                  label={t("connections.fields.sftpPassword")}
                  description={c.targetSftp?.hasPassword ? t("connections.fields.sftpPasswordSet") : undefined}
                  autoComplete="new-password"
                  {...connForm.getInputProps("sftpPassword")}
                />
                <Textarea
                  label={t("connections.fields.sftpPrivateKey")}
                  description={c.targetSftp?.hasPrivateKey ? t("connections.fields.sftpPrivateKeySet") : t("connections.fields.sftpPrivateKeyDesc")}
                  autosize minRows={3} maxRows={10}
                  placeholder="-----BEGIN OPENSSH PRIVATE KEY-----"
                  {...connForm.getInputProps("sftpPrivateKey")}
                />
              </>
            )}
            <Button type="submit" loading={saveConn.isPending}>{t("common.save")}</Button>
          </Stack>
        </form>
      </Modal>
    </>
  );
}
