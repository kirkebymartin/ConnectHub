import { Alert, Button, Card, NumberInput, PasswordInput, Select, Stack, TextInput, Textarea, Title, Group, Text } from "@mantine/core";
import { useForm } from "@mantine/form";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useNavigate } from "react-router-dom";
import { notifications } from "@mantine/notifications";
import { Trans, useTranslation } from "react-i18next";
import { useEffect } from "react";
import { api, ApiClientSummary, ApplicationSystem, Connection, Municipality, PricingPlan } from "../api/client";
import { useAuth } from "../auth/AuthContext";

export default function NewConnectionPage() {
  const { t } = useTranslation();
  const nav = useNavigate();
  const auth = useAuth();

  // Source = systems calling us (REST, incoming webhook).
  // Target = destinations we push to (REST, outgoing webhook, SFTP).
  const sourceTransportOptions = [
    { value: "1", label: t("transport.1") },
    { value: "2", label: t("transport.2") }
  ];
  const targetTransportOptions = [
    { value: "1", label: t("transport.1") },
    { value: "3", label: t("transport.3") },
    { value: "4", label: t("transport.4") }
  ];

  const municipalities = useQuery({
    queryKey: ["municipalities"],
    queryFn: async () => (await api.get<Municipality[]>("/api/municipalities")).data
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

  const form = useForm({
    initialValues: {
      municipalityId: "",
      name: "",
      description: "",
      sourceApplicationSystemId: "",
      sourceTransport: "2",
      sourceApiClientId: "",
      targetApplicationSystemId: "",
      targetTransport: "1",
      targetBaseUrl: "",
      targetApiClientId: "",
      targetTokenUrl: "",
      pricingPlanId: "",
      billingPeriod: "1",
      sftpHost: "",
      sftpPort: 22,
      sftpPath: "/",
      sftpUsername: "",
      sftpPassword: "",
      sftpPrivateKey: ""
    }
  });

  const create = useMutation({
    mutationFn: async (v: typeof form.values) => {
      const isSftp = Number(v.targetTransport) === 4;
      return (await api.post<Connection>("/api/connections", {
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
          password: v.sftpPassword || null,
          privateKey: v.sftpPrivateKey || null
        } : null
      })).data;
    },
    onSuccess: (c) => {
      notifications.show({ message: t("connections.createdMessage") });
      nav(`/connections/${c.id}`);
    },
    onError: (e: any) =>
      notifications.show({ color: "red", message: e?.response?.data?.error ?? e?.response?.data?.title ?? t("connections.createFailed") })
  });

  const munOptions = municipalities.data?.map((m) => ({ value: m.id, label: `${m.name} (${m.code})` })) ?? [];
  const sysOptions = systems.data?.map((s) => ({ value: s.id, label: s.name })) ?? [];

  // For non-admin users the API only returns their own municipality, so we
  // auto-select it and lock the dropdown to avoid an unnecessary click.
  useEffect(() => {
    if (!auth.isSystemAdmin && municipalities.data?.length === 1 && !form.values.municipalityId) {
      form.setFieldValue("municipalityId", municipalities.data[0].id);
    }
  }, [auth.isSystemAdmin, municipalities.data]);

  const clientsForMunicipality = allClients.data?.filter(
    (c) => c.isActive && c.municipalityId === form.values.municipalityId
  ) ?? [];
  const clientOptionsForSystem = (systemId: string) =>
    clientsForMunicipality
      .filter((c) => !systemId || !c.applicationSystemId || c.applicationSystemId === systemId)
      .map((c) => ({ value: c.id, label: `${c.displayName} (${c.clientId})` }));

  const noMunicipality = !form.values.municipalityId;
  const noClients = !noMunicipality && clientsForMunicipality.length === 0;

  return (
    <>
      <Title order={2} mb="md">{t("connections.newTitle")}</Title>
      <Card withBorder maw={760}>
        <form onSubmit={form.onSubmit((v) => create.mutate(v))}>
          <Stack>
            <Select
              label={t("connections.fields.municipality")}
              required
              data={munOptions}
              disabled={!auth.isSystemAdmin}
              {...form.getInputProps("municipalityId")}
            />
            <TextInput label={t("connections.fields.name")} required {...form.getInputProps("name")} />
            <Textarea label={t("connections.fields.description")} {...form.getInputProps("description")} />

            <Group grow>
              <Select
                label={t("connections.fields.pricingPlan")}
                
                data={(plans.data ?? []).map((p) => ({
                  value: p.id,
                  label: `${p.name} (${p.monthlyPrice.toFixed(0)} ${p.currency}/mo)`
                }))}
                clearable
                {...form.getInputProps("pricingPlanId")}
              />
              <Select
                label={t("connections.fields.billingPeriod")}
                data={[
                  { value: "1", label: t("billing.period.1") },
                  { value: "2", label: t("billing.period.2") }
                ]}
                {...form.getInputProps("billingPeriod")}
              />
            </Group>

            {noClients && (
              <Alert color="yellow" title={t("connections.noClientsTitle")}>
                <Trans i18nKey="connections.noClientsBody" components={{ b: <b /> }} />
              </Alert>
            )}

            <Title order={4} mt="sm">{t("connections.sourceHeading")}</Title>
            <Group grow>
              <Select label={t("connections.fields.sourceSystem")} required data={sysOptions} {...form.getInputProps("sourceApplicationSystemId")} />
              <Select label={t("connections.fields.sourceTransport")} data={sourceTransportOptions} {...form.getInputProps("sourceTransport")} />
            </Group>
            <Select
              label={t("connections.fields.sourceApiClient")}
              description={t("connections.fields.sourceApiClientDesc")}
              placeholder={t("connections.pickClientPlaceholder")}
              data={clientOptionsForSystem(form.values.sourceApplicationSystemId)}
              disabled={noMunicipality}
              clearable
              {...form.getInputProps("sourceApiClientId")}
            />

            <Title order={4} mt="sm">{t("connections.targetHeading")}</Title>
            <Group grow>
              <Select label={t("connections.fields.targetSystem")} required data={sysOptions} {...form.getInputProps("targetApplicationSystemId")} />
              <Select label={t("connections.fields.targetTransport")} data={targetTransportOptions} {...form.getInputProps("targetTransport")} />
            </Group>
            {form.values.targetTransport !== "4" && (
              <>
                <TextInput label={t("connections.fields.targetBaseUrl")} placeholder="https://target.example.com" {...form.getInputProps("targetBaseUrl")} />
                <Select
                  label={t("connections.fields.targetApiClient")}
                  description={t("connections.fields.targetApiClientDesc")}
                  placeholder={t("connections.pickClientPlaceholder")}
                  data={clientOptionsForSystem(form.values.targetApplicationSystemId)}
                  disabled={noMunicipality}
                  clearable
                  {...form.getInputProps("targetApiClientId")}
                />
                <TextInput
                  label={t("connections.fields.targetTokenUrl")}
                  description={t("connections.fields.targetTokenUrlDesc")}
                  placeholder="https://idp.example.com/oauth2/token"
                  {...form.getInputProps("targetTokenUrl")}
                />
              </>
            )}

            {form.values.targetTransport === "4" && (
              <>
                <Title order={5} mt="sm">{t("connections.sftpHeading")}</Title>
                <Group grow>
                  <TextInput label={t("connections.fields.sftpHost")} placeholder="sftp.example.com" required {...form.getInputProps("sftpHost")} />
                  <NumberInput label={t("connections.fields.sftpPort")} min={1} max={65535} {...form.getInputProps("sftpPort")} />
                </Group>
                <TextInput label={t("connections.fields.sftpPath")} placeholder="/uploads" required {...form.getInputProps("sftpPath")} />
                <TextInput label={t("connections.fields.sftpUsername")} required {...form.getInputProps("sftpUsername")} />
                <PasswordInput label={t("connections.fields.sftpPassword")} autoComplete="new-password" {...form.getInputProps("sftpPassword")} />
                <Textarea
                  label={t("connections.fields.sftpPrivateKey")}
                  description={t("connections.fields.sftpPrivateKeyDesc")}
                  autosize minRows={3} maxRows={10}
                  placeholder="-----BEGIN OPENSSH PRIVATE KEY-----"
                  {...form.getInputProps("sftpPrivateKey")}
                />
              </>
            )}

            <Text size="xs" c="dimmed">{t("connections.clientPickHint")}</Text>

            <Button type="submit" loading={create.isPending}>{t("common.create")}</Button>
          </Stack>
        </form>
      </Card>
    </>
  );
}
