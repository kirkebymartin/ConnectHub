import {
  ActionIcon, Badge, Button, Card, Group, Modal, NumberInput, Select, SimpleGrid, Stack, Switch,
  Table, Tabs, Text, TextInput, Textarea, Title
} from "@mantine/core";
import { useForm } from "@mantine/form";
import { useDisclosure } from "@mantine/hooks";
import { modals } from "@mantine/modals";
import { notifications } from "@mantine/notifications";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { IconPencil, IconTrash } from "@tabler/icons-react";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import {
  api, BillingOverview, Invoice, InvoiceSummary, Municipality, PaymentMethod, PricingPlan
} from "../api/client";
import { useAuth } from "../auth/AuthContext";

function formatCurrency(amount: number, currency: string, lang: string) {
  try {
    return new Intl.NumberFormat(lang, { style: "currency", currency }).format(amount);
  } catch {
    return `${amount.toFixed(2)} ${currency}`;
  }
}

function formatNumber(n: number, lang: string) {
  return new Intl.NumberFormat(lang).format(n);
}

export default function BillingPage() {
  const { t, i18n } = useTranslation();
  const auth = useAuth();
  const lang = i18n.language.startsWith("en") ? "en-GB" : "da-DK";

  return (
    <Tabs defaultValue="overview" keepMounted={false}>
      <Tabs.List mb="md">
        <Tabs.Tab value="overview">{t("billing.tabs.overview")}</Tabs.Tab>
        <Tabs.Tab value="invoices">{t("billing.tabs.invoices")}</Tabs.Tab>
        <Tabs.Tab value="paymentMethod">{t("billing.tabs.paymentMethod")}</Tabs.Tab>
        {auth.isSystemAdmin && <Tabs.Tab value="plans">{t("billing.tabs.plans")}</Tabs.Tab>}
      </Tabs.List>
      <Tabs.Panel value="overview"><OverviewTab lang={lang} /></Tabs.Panel>
      <Tabs.Panel value="invoices"><InvoicesTab lang={lang} /></Tabs.Panel>
      <Tabs.Panel value="paymentMethod"><PaymentMethodTab /></Tabs.Panel>
      {auth.isSystemAdmin && (<Tabs.Panel value="plans"><PlansTab lang={lang} /></Tabs.Panel>)}
    </Tabs>
  );
}

// --- Overview tab -------------------------------------------------------

function OverviewTab({ lang }: { lang: string }) {
  const { t } = useTranslation();
  const overview = useQuery({
    queryKey: ["billing-overview"],
    queryFn: async () => (await api.get<BillingOverview>("/api/billing/overview")).data,
    refetchInterval: 60_000
  });

  const data = overview.data;
  const currency = data?.currency ?? "DKK";

  return (
    <Stack gap="lg">
      <Group justify="space-between" align="flex-end">
        <div>
          <Title order={2}>{t("billing.title")}</Title>
          <Text c="dimmed" size="sm">{t("billing.overviewTitle")}</Text>
        </div>
        {data && (
          <Text c="dimmed" size="xs">
            {t("billing.generatedAt", { time: new Date(data.generatedAt).toLocaleString(lang) })}
          </Text>
        )}
      </Group>

      {data && (
        <SimpleGrid cols={{ base: 1, sm: 2 }}>
          <Card withBorder>
            <Text c="dimmed" size="sm">{t("billing.totalMonthly")}</Text>
            <Title order={2}>{formatCurrency(data.totalMonthlyPrice, currency, lang)}</Title>
          </Card>
          <Card withBorder>
            <Text c="dimmed" size="sm">{t("billing.totalYearly")}</Text>
            <Title order={2}>{formatCurrency(data.totalYearlyPrice, currency, lang)}</Title>
          </Card>
        </SimpleGrid>
      )}

      {data && data.municipalities.length === 0 && (
        <Card withBorder><Text c="dimmed">{t("billing.noData")}</Text></Card>
      )}

      {data?.municipalities.map((m) => (
        <Card key={m.municipalityId} withBorder>
          <Group justify="space-between" mb="sm">
            <Title order={4}>{m.municipalityName}</Title>
            <Text c="dimmed" size="sm">
              {t("billing.municipalityTotal", { price: formatCurrency(m.totalMonthlyPrice, m.currency, lang) })}
            </Text>
          </Group>
          <Table striped withTableBorder>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>{t("billing.columns.connection")}</Table.Th>
                <Table.Th>{t("billing.columns.plan")}</Table.Th>
                <Table.Th>{t("billing.columns.period")}</Table.Th>
                <Table.Th>{t("billing.columns.tier")}</Table.Th>
                <Table.Th>{t("billing.columns.usage")}</Table.Th>
                <Table.Th>{t("billing.columns.price")}</Table.Th>
                <Table.Th>{t("billing.columns.status")}</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {m.connections.map((c) => {
                const tier =
                  c.tierMinTransfers == null ? "—" :
                  c.tierMaxTransfers == null
                    ? t("billing.tierUnlimited", { min: formatNumber(c.tierMinTransfers, lang) })
                    : t("billing.tierLabel", {
                        min: formatNumber(c.tierMinTransfers, lang),
                        max: formatNumber(c.tierMaxTransfers, lang)
                      });
                return (
                  <Table.Tr key={c.connectionId}>
                    <Table.Td>{c.connectionName}</Table.Td>
                    <Table.Td>{c.pricingPlanName ?? <Text c="dimmed" size="sm">{t("billing.noPlan")}</Text>}</Table.Td>
                    <Table.Td>{t(`billing.period.${c.billingPeriod}`)}</Table.Td>
                    <Table.Td>{tier}</Table.Td>
                    <Table.Td>{formatNumber(c.currentPeriodTransfers, lang)}</Table.Td>
                    <Table.Td>{c.periodPrice != null ? formatCurrency(c.periodPrice, c.currency ?? m.currency, lang) : "—"}</Table.Td>
                    <Table.Td>
                      {c.pricingPlanId == null
                        ? <Badge color="gray">{t("billing.noPlan")}</Badge>
                        : c.isOverLimit
                          ? <Badge color="red">{t("billing.overLimit")}</Badge>
                          : <Badge color="green">{t("billing.withinLimit")}</Badge>}
                    </Table.Td>
                  </Table.Tr>
                );
              })}
            </Table.Tbody>
          </Table>
        </Card>
      ))}
    </Stack>
  );
}

// --- Plans tab (SystemAdmin only) ---------------------------------------

type PlanFormValues = {
  name: string; description: string;
  minTransfers: number; maxTransfers: number | "";
  monthlyPrice: number; yearlyPrice: number;
  currency: string; isActive: boolean;
};

function PlansTab({ lang }: { lang: string }) {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [opened, { open, close }] = useDisclosure(false);
  const [editing, setEditing] = useState<PricingPlan | null>(null);

  const plans = useQuery({
    queryKey: ["pricing-plans", "all"],
    queryFn: async () => (await api.get<PricingPlan[]>("/api/pricing-plans?includeInactive=true")).data
  });

  const form = useForm<PlanFormValues>({
    initialValues: {
      name: "", description: "",
      minTransfers: 0, maxTransfers: "",
      monthlyPrice: 0, yearlyPrice: 0,
      currency: "DKK", isActive: true
    }
  });

  const save = useMutation({
    mutationFn: async (v: PlanFormValues) => {
      const body = {
        name: v.name,
        description: v.description || null,
        minTransfers: v.minTransfers,
        maxTransfers: v.maxTransfers === "" ? null : v.maxTransfers,
        monthlyPrice: v.monthlyPrice,
        yearlyPrice: v.yearlyPrice,
        currency: v.currency || "DKK",
        isActive: v.isActive
      };
      return editing
        ? (await api.put<PricingPlan>(`/api/pricing-plans/${editing.id}`, body)).data
        : (await api.post<PricingPlan>("/api/pricing-plans", body)).data;
    },
    onSuccess: () => {
      notifications.show({ message: editing ? t("plans.updatedMessage") : t("plans.createdMessage") });
      qc.invalidateQueries({ queryKey: ["pricing-plans"] });
      qc.invalidateQueries({ queryKey: ["billing-overview"] });
      setEditing(null);
      form.reset();
      close();
    }
  });

  const del = useMutation({
    mutationFn: async (id: string) => api.delete(`/api/pricing-plans/${id}`),
    onSuccess: () => {
      notifications.show({ message: t("plans.deletedMessage") });
      qc.invalidateQueries({ queryKey: ["pricing-plans"] });
    },
    onError: (e: any) =>
      notifications.show({ color: "red", message: e?.response?.data?.detail ?? t("plans.deleteInUse") })
  });

  const startNew = () => { setEditing(null); form.reset(); open(); };
  const startEdit = (p: PricingPlan) => {
    setEditing(p);
    form.setValues({
      name: p.name,
      description: p.description ?? "",
      minTransfers: p.minTransfers,
      maxTransfers: p.maxTransfers ?? "",
      monthlyPrice: p.monthlyPrice,
      yearlyPrice: p.yearlyPrice,
      currency: p.currency,
      isActive: p.isActive
    });
    open();
  };

  const confirmDelete = (p: PricingPlan) => modals.openConfirmModal({
    title: t("plans.deleteConfirmTitle", { name: p.name }),
    children: <Text size="sm">{t("plans.deleteConfirmBody")}</Text>,
    labels: { confirm: t("common.delete"), cancel: t("common.cancel") },
    confirmProps: { color: "red" },
    onConfirm: () => del.mutate(p.id)
  });

  return (
    <>
      <Group justify="space-between" mb="md">
        <div>
          <Title order={2}>{t("plans.title")}</Title>
          <Text c="dimmed" size="sm">{t("plans.description")}</Text>
        </div>
        <Button onClick={startNew}>{t("plans.newButton")}</Button>
      </Group>

      <Table striped withTableBorder>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>{t("plans.columns.name")}</Table.Th>
            <Table.Th>{t("plans.columns.range")}</Table.Th>
            <Table.Th>{t("plans.columns.monthly")}</Table.Th>
            <Table.Th>{t("plans.columns.yearly")}</Table.Th>
            <Table.Th>{t("plans.columns.currency")}</Table.Th>
            <Table.Th>{t("plans.columns.used")}</Table.Th>
            <Table.Th>{t("plans.columns.status")}</Table.Th>
            <Table.Th></Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {plans.data?.map((p) => (
            <Table.Tr key={p.id}>
              <Table.Td>{p.name}</Table.Td>
              <Table.Td>
                {p.maxTransfers == null
                  ? t("billing.tierUnlimited", { min: formatNumber(p.minTransfers, lang) })
                  : t("billing.tierLabel", {
                      min: formatNumber(p.minTransfers, lang),
                      max: formatNumber(p.maxTransfers, lang)
                    })}
              </Table.Td>
              <Table.Td>{formatCurrency(p.monthlyPrice, p.currency, lang)}</Table.Td>
              <Table.Td>{formatCurrency(p.yearlyPrice, p.currency, lang)}</Table.Td>
              <Table.Td>{p.currency}</Table.Td>
              <Table.Td>{t("plans.usedByCount", { count: p.connectionCount })}</Table.Td>
              <Table.Td>
                <Badge color={p.isActive ? "green" : "gray"}>
                  {p.isActive ? t("common.active") : t("common.disabled")}
                </Badge>
              </Table.Td>
              <Table.Td>
                <Group gap={4}>
                  <ActionIcon variant="subtle" onClick={() => startEdit(p)} title={t("common.edit")}>
                    <IconPencil size={16} />
                  </ActionIcon>
                  <ActionIcon
                    variant="subtle"
                    color="red"
                    disabled={p.connectionCount > 0}
                    onClick={() => confirmDelete(p)}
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

      <Modal
        opened={opened}
        onClose={() => { setEditing(null); close(); }}
        title={editing ? t("plans.modalTitleEdit", { name: editing.name }) : t("plans.modalTitleNew")}
        size="lg"
      >
        <form onSubmit={form.onSubmit((v) => save.mutate(v))}>
          <Stack>
            <TextInput label={t("plans.fields.name")} required {...form.getInputProps("name")} />
            <Textarea label={t("plans.fields.description")} {...form.getInputProps("description")} />
            <Group grow>
              <NumberInput label={t("plans.fields.minTransfers")} min={0} {...form.getInputProps("minTransfers")} />
              <NumberInput label={t("plans.fields.maxTransfers")} min={0} {...form.getInputProps("maxTransfers")} />
            </Group>
            <Group grow>
              <NumberInput label={t("plans.fields.monthlyPrice")} min={0} decimalScale={2} {...form.getInputProps("monthlyPrice")} />
              <NumberInput label={t("plans.fields.yearlyPrice")} min={0} decimalScale={2} {...form.getInputProps("yearlyPrice")} />
            </Group>
            <Select
              label={t("plans.fields.currency")}
              data={["DKK", "EUR"]}
              {...form.getInputProps("currency")}
            />
            {editing && <Switch label={t("plans.fields.active")} {...form.getInputProps("isActive", { type: "checkbox" })} />}
            <Button type="submit" loading={save.isPending}>{editing ? t("common.save") : t("common.create")}</Button>
          </Stack>
        </form>
      </Modal>
    </>
  );
}

// --- Invoices tab -------------------------------------------------------

function InvoicesTab({ lang }: { lang: string }) {
  const { t } = useTranslation();
  const auth = useAuth();
  const qc = useQueryClient();
  const [generateOpened, { open: openGen, close: closeGen }] = useDisclosure(false);
  const [detailId, setDetailId] = useState<string | null>(null);

  const invoices = useQuery({
    queryKey: ["invoices"],
    queryFn: async () => (await api.get<InvoiceSummary[]>("/api/invoices")).data
  });
  const municipalities = useQuery({
    queryKey: ["municipalities"],
    queryFn: async () => (await api.get<Municipality[]>("/api/municipalities")).data
  });

  const genForm = useForm({
    initialValues: { municipalityId: "", billingPeriod: "1" }
  });

  const generate = useMutation({
    mutationFn: async (v: typeof genForm.values) =>
      (await api.post<Invoice>("/api/invoices/generate", {
        municipalityId: v.municipalityId,
        billingPeriod: Number(v.billingPeriod),
        periodStart: null,
        periodEnd: null
      })).data,
    onSuccess: () => {
      notifications.show({ message: t("invoices.generatedMessage") });
      qc.invalidateQueries({ queryKey: ["invoices"] });
      genForm.reset();
      closeGen();
    },
    onError: (e: any) =>
      notifications.show({ color: "red", message: e?.response?.data?.detail ?? t("common.failed") })
  });

  const send = useMutation({
    mutationFn: async (id: string) => api.post(`/api/invoices/${id}/send`),
    onSuccess: () => {
      notifications.show({ message: t("invoices.sentMessage") });
      qc.invalidateQueries({ queryKey: ["invoices"] });
    }
  });
  const markPaid = useMutation({
    mutationFn: async (id: string) => api.post(`/api/invoices/${id}/mark-paid`),
    onSuccess: () => {
      notifications.show({ message: t("invoices.paidMessage") });
      qc.invalidateQueries({ queryKey: ["invoices"] });
    }
  });

  const munOptions = municipalities.data?.map((m) => ({ value: m.id, label: m.name })) ?? [];
  const statusColor = (s: number) =>
    ({ 0: "gray", 1: "blue", 2: "cyan", 3: "green", 4: "red", 5: "gray" } as Record<number, string>)[s] ?? "gray";

  return (
    <>
      <Group justify="space-between" mb="md">
        <Title order={2}>{t("invoices.title")}</Title>
        {auth.isSystemAdmin && <Button onClick={openGen}>{t("invoices.generate")}</Button>}
      </Group>

      {invoices.data && invoices.data.length === 0 && (
        <Card withBorder><Text c="dimmed">{t("invoices.noInvoices")}</Text></Card>
      )}

      {invoices.data && invoices.data.length > 0 && (
        <Table striped withTableBorder highlightOnHover>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>{t("invoices.columns.number")}</Table.Th>
              <Table.Th>{t("invoices.columns.municipality")}</Table.Th>
              <Table.Th>{t("invoices.columns.issued")}</Table.Th>
              <Table.Th>{t("invoices.columns.due")}</Table.Th>
              <Table.Th>{t("invoices.columns.period")}</Table.Th>
              <Table.Th>{t("invoices.columns.total")}</Table.Th>
              <Table.Th>{t("invoices.columns.status")}</Table.Th>
              <Table.Th></Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {invoices.data.map((i) => (
              <Table.Tr key={i.id} style={{ cursor: "pointer" }}>
                <Table.Td onClick={() => setDetailId(i.id)}><Text ff="monospace">{i.invoiceNumber}</Text></Table.Td>
                <Table.Td onClick={() => setDetailId(i.id)}>{i.municipalityName}</Table.Td>
                <Table.Td onClick={() => setDetailId(i.id)}>{new Date(i.issuedAt).toLocaleDateString(lang)}</Table.Td>
                <Table.Td onClick={() => setDetailId(i.id)}>{new Date(i.dueAt).toLocaleDateString(lang)}</Table.Td>
                <Table.Td onClick={() => setDetailId(i.id)}>{t(`billing.period.${i.billingPeriod}`)}</Table.Td>
                <Table.Td onClick={() => setDetailId(i.id)}>{formatCurrency(i.total, i.currency, lang)}</Table.Td>
                <Table.Td onClick={() => setDetailId(i.id)}>
                  <Badge color={statusColor(i.status)}>{t(`invoices.status.${i.status}`)}</Badge>
                </Table.Td>
                <Table.Td>
                  {auth.isSystemAdmin && (
                    <Group gap={4}>
                      {i.status === 1 && (
                        <Button size="xs" variant="light" onClick={() => send.mutate(i.id)}>{t("invoices.send")}</Button>
                      )}
                      {(i.status === 1 || i.status === 2 || i.status === 4) && (
                        <Button size="xs" variant="light" color="green" onClick={() => markPaid.mutate(i.id)}>
                          {t("invoices.markPaid")}
                        </Button>
                      )}
                    </Group>
                  )}
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      )}

      {/* Generate modal */}
      <Modal opened={generateOpened} onClose={closeGen} title={t("invoices.generateTitle")} size="md">
        <form onSubmit={genForm.onSubmit((v) => generate.mutate(v))}>
          <Stack>
            <Select
              label={t("invoices.fields.municipality")} required
              data={munOptions} {...genForm.getInputProps("municipalityId")}
            />
            <Select
              label={t("invoices.fields.billingPeriod")}
              data={[
                { value: "1", label: t("billing.period.1") },
                { value: "2", label: t("billing.period.2") }
              ]}
              {...genForm.getInputProps("billingPeriod")}
            />
            <Button type="submit" loading={generate.isPending}>{t("invoices.generate")}</Button>
          </Stack>
        </form>
      </Modal>

      <InvoiceDetailModal invoiceId={detailId} onClose={() => setDetailId(null)} lang={lang} />
    </>
  );
}

function InvoiceDetailModal({ invoiceId, onClose, lang }: { invoiceId: string | null; onClose: () => void; lang: string }) {
  const { t } = useTranslation();
  const detail = useQuery({
    queryKey: ["invoice", invoiceId],
    queryFn: async () => (await api.get<Invoice>(`/api/invoices/${invoiceId}`)).data,
    enabled: !!invoiceId
  });
  const inv = detail.data;
  return (
    <Modal opened={!!invoiceId} onClose={onClose} size="lg" title={inv ? inv.invoiceNumber : t("common.loading")}>
      {inv && (
        <Stack>
          <Group justify="space-between">
            <Stack gap={2}>
              <Text fw={600}>{inv.municipalityName}</Text>
              <Text size="sm" c="dimmed">
                {new Date(inv.periodStart).toLocaleDateString(lang)} – {new Date(inv.periodEnd).toLocaleDateString(lang)}
              </Text>
            </Stack>
            <Badge size="lg">{t(`invoices.status.${inv.status}`)}</Badge>
          </Group>
          <Text size="sm" fw={600}>{t("invoices.lineHeader")}</Text>
          <Table withTableBorder>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>{t("invoices.lineColumns.description")}</Table.Th>
                <Table.Th ta="right">{t("invoices.lineColumns.quantity")}</Table.Th>
                <Table.Th ta="right">{t("invoices.lineColumns.unitPrice")}</Table.Th>
                <Table.Th ta="right">{t("invoices.lineColumns.total")}</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {inv.lines.map((l) => (
                <Table.Tr key={l.id}>
                  <Table.Td>{l.description}</Table.Td>
                  <Table.Td ta="right">{l.quantity}</Table.Td>
                  <Table.Td ta="right">{formatCurrency(l.unitPrice, l.currency, lang)}</Table.Td>
                  <Table.Td ta="right">{formatCurrency(l.lineTotal, l.currency, lang)}</Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
          <Group justify="flex-end" gap="xl">
            <Text size="sm">{t("invoices.summary.subtotal")}: {formatCurrency(inv.subtotal, inv.currency, lang)}</Text>
            <Text size="sm">{t("invoices.summary.vat", { rate: Math.round(inv.vatRate * 100) })}: {formatCurrency(inv.vatAmount, inv.currency, lang)}</Text>
            <Text fw={700}>{t("invoices.summary.total")}: {formatCurrency(inv.total, inv.currency, lang)}</Text>
          </Group>
          {inv.deliveryNote && (
            <Text size="xs" c="dimmed">{t("invoices.delivery", { note: inv.deliveryNote })}</Text>
          )}
        </Stack>
      )}
    </Modal>
  );
}

// --- Payment method tab -------------------------------------------------

function PaymentMethodTab() {
  const { t } = useTranslation();
  const auth = useAuth();
  const qc = useQueryClient();

  const municipalities = useQuery({
    queryKey: ["municipalities"],
    queryFn: async () => (await api.get<Municipality[]>("/api/municipalities")).data
  });

  const [selectedMun, setSelectedMun] = useState<string | null>(null);
  // Auto-pick for non-admins (API returns only their tenant).
  if (!selectedMun && municipalities.data?.length === 1) {
    setTimeout(() => setSelectedMun(municipalities.data![0].id), 0);
  }

  const pm = useQuery({
    queryKey: ["payment-method", selectedMun],
    queryFn: async () => {
      try {
        return (await api.get<PaymentMethod>(`/api/municipalities/${selectedMun}/payment-method`)).data;
      } catch (e: any) {
        if (e?.response?.status === 404) return null;
        throw e;
      }
    },
    enabled: !!selectedMun
  });

  const form = useForm({
    initialValues: {
      type: "1",
      invoiceEmail: "", invoiceAddress: "", invoiceReference: "",
      cardHolderName: "", cardLast4: "",
      cardExpiryMonth: 1, cardExpiryYear: new Date().getFullYear(),
      bankRegistration: "", bankAccount: ""
    }
  });

  // Populate form when the loaded payment method changes.
  if (pm.data && form.values.type === "1" && pm.data.type !== 1 && !form.isDirty()) {
    form.setValues({
      type: String(pm.data.type),
      invoiceEmail: pm.data.invoiceEmail ?? "",
      invoiceAddress: pm.data.invoiceAddress ?? "",
      invoiceReference: pm.data.invoiceReference ?? "",
      cardHolderName: pm.data.cardHolderName ?? "",
      cardLast4: pm.data.cardLast4 ?? "",
      cardExpiryMonth: pm.data.cardExpiryMonth ?? 1,
      cardExpiryYear: pm.data.cardExpiryYear ?? new Date().getFullYear(),
      bankRegistration: pm.data.bankRegistration ?? "",
      bankAccount: pm.data.bankAccount ?? ""
    });
  }

  const save = useMutation({
    mutationFn: async (v: typeof form.values) =>
      (await api.put<PaymentMethod>(`/api/municipalities/${selectedMun}/payment-method`, {
        type: Number(v.type),
        invoiceEmail: v.invoiceEmail || null,
        invoiceAddress: v.invoiceAddress || null,
        invoiceReference: v.invoiceReference || null,
        cardHolderName: v.cardHolderName || null,
        cardLast4: v.cardLast4 || null,
        cardExpiryMonth: v.cardExpiryMonth || null,
        cardExpiryYear: v.cardExpiryYear || null,
        bankRegistration: v.bankRegistration || null,
        bankAccount: v.bankAccount || null
      })).data,
    onSuccess: () => {
      notifications.show({ message: t("paymentMethod.saveSuccess") });
      qc.invalidateQueries({ queryKey: ["payment-method", selectedMun] });
    }
  });

  const typeOptions = [
    { value: "1", label: t("paymentMethod.types.1") },
    { value: "2", label: t("paymentMethod.types.2") },
    { value: "3", label: t("paymentMethod.types.3") }
  ];

  return (
    <Stack>
      <div>
        <Title order={2}>{t("paymentMethod.title")}</Title>
        <Text c="dimmed" size="sm">{t("paymentMethod.description")}</Text>
      </div>

      {auth.isSystemAdmin && (
        <Select
          label={t("paymentMethod.selectMunicipality")}
          data={municipalities.data?.map((m) => ({ value: m.id, label: m.name })) ?? []}
          value={selectedMun}
          onChange={setSelectedMun}
        />
      )}

      {selectedMun && (
        <Card withBorder maw={640}>
          <form onSubmit={form.onSubmit((v) => save.mutate(v))}>
            <Stack>
              <Select label={t("paymentMethod.method")} data={typeOptions} {...form.getInputProps("type")} />

              {form.values.type === "1" && (
                <>
                  <TextInput label={t("paymentMethod.invoice.email")} {...form.getInputProps("invoiceEmail")} />
                  <Textarea label={t("paymentMethod.invoice.address")} autosize minRows={2} {...form.getInputProps("invoiceAddress")} />
                  <TextInput label={t("paymentMethod.invoice.reference")} {...form.getInputProps("invoiceReference")} />
                </>
              )}
              {form.values.type === "2" && (
                <>
                  <TextInput label={t("paymentMethod.card.holder")} {...form.getInputProps("cardHolderName")} />
                  <TextInput label={t("paymentMethod.card.last4")} maxLength={4} {...form.getInputProps("cardLast4")} />
                  <Group grow>
                    <NumberInput label={t("paymentMethod.card.expiryMonth")} min={1} max={12} {...form.getInputProps("cardExpiryMonth")} />
                    <NumberInput label={t("paymentMethod.card.expiryYear")} min={2024} max={2099} {...form.getInputProps("cardExpiryYear")} />
                  </Group>
                  <Text size="xs" c="dimmed">{t("paymentMethod.card.note")}</Text>
                </>
              )}
              {form.values.type === "3" && (
                <Group grow>
                  <TextInput label={t("paymentMethod.bank.registration")} {...form.getInputProps("bankRegistration")} />
                  <TextInput label={t("paymentMethod.bank.account")} {...form.getInputProps("bankAccount")} />
                </Group>
              )}

              <Button type="submit" loading={save.isPending}>{t("common.save")}</Button>
            </Stack>
          </form>
        </Card>
      )}
    </Stack>
  );
}
