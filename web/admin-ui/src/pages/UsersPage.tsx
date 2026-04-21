import {
  Badge, Button, Group, Modal, MultiSelect, PasswordInput, Select, Stack, Table,
  TextInput, Title, Text
} from "@mantine/core";
import { useForm } from "@mantine/form";
import { useDisclosure } from "@mantine/hooks";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { notifications } from "@mantine/notifications";
import { useTranslation } from "react-i18next";
import { useEffect } from "react";
import { api, Municipality } from "../api/client";
import { useAuth } from "../auth/AuthContext";

type User = {
  id: string; userName: string; email: string; displayName?: string;
  municipalityId?: string; municipalityName?: string;
  roles: string[]; isLockedOut: boolean;
};

// Role names are identifiers, kept language-neutral.
const allRoleOptions = ["SystemAdmin", "MunicipalityAdmin", "Operator"];
const tenantScopedRoleOptions = ["MunicipalityAdmin", "Operator"];

export default function UsersPage() {
  const { t } = useTranslation();
  const auth = useAuth();
  const qc = useQueryClient();
  const [opened, { open, close }] = useDisclosure(false);

  const users = useQuery({
    queryKey: ["users"],
    queryFn: async () => (await api.get<User[]>("/api/users")).data
  });
  const municipalities = useQuery({
    queryKey: ["municipalities"],
    queryFn: async () => (await api.get<Municipality[]>("/api/municipalities")).data
  });

  const form = useForm({
    initialValues: {
      email: "", password: "", displayName: "",
      municipalityId: "" as string,
      roles: ["MunicipalityAdmin"] as string[]
    },
    validate: {
      email: (v) => /.+@.+/.test(v) ? null : t("login.invalidEmail"),
      password: (v) => v.length >= 8 ? null : t("login.passwordMin")
    }
  });

  // Non-admins can only assign users to their own municipality.
  useEffect(() => {
    if (!auth.isSystemAdmin && municipalities.data?.length === 1 && !form.values.municipalityId) {
      form.setFieldValue("municipalityId", municipalities.data[0].id);
    }
  }, [auth.isSystemAdmin, municipalities.data]);

  const create = useMutation({
    mutationFn: async (v: typeof form.values) =>
      (await api.post<User>("/api/users", {
        email: v.email,
        password: v.password,
        displayName: v.displayName || null,
        municipalityId: v.municipalityId || null,
        roles: v.roles
      })).data,
    onSuccess: () => {
      notifications.show({ message: t("users.createdMessage") });
      qc.invalidateQueries({ queryKey: ["users"] });
      form.reset();
      close();
    },
    onError: (e: any) => {
      const msg = e?.response?.data?.errors?.join(", ")
        ?? e?.response?.data?.error
        ?? t("users.createFailed");
      notifications.show({ color: "red", message: msg });
    }
  });

  const disable = useMutation({
    mutationFn: async (id: string) => api.post(`/api/users/${id}/disable`),
    onSuccess: () => {
      notifications.show({ message: t("users.disabledMessage") });
      qc.invalidateQueries({ queryKey: ["users"] });
    }
  });
  const enable = useMutation({
    mutationFn: async (id: string) => api.post(`/api/users/${id}/enable`),
    onSuccess: () => {
      notifications.show({ message: t("users.enabledMessage") });
      qc.invalidateQueries({ queryKey: ["users"] });
    }
  });

  const munOptions = municipalities.data?.map((m) => ({ value: m.id, label: m.name })) ?? [];

  return (
    <>
      <Group justify="space-between" mb="md">
        <div>
          <Title order={2}>{t("users.title")}</Title>
        </div>
        <Button onClick={open}>{t("users.newButton")}</Button>
      </Group>

      <Table striped withTableBorder>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>{t("users.columns.email")}</Table.Th>
            <Table.Th>{t("users.columns.name")}</Table.Th>
            <Table.Th>{t("users.columns.municipality")}</Table.Th>
            <Table.Th>{t("users.columns.roles")}</Table.Th>
            <Table.Th>{t("users.columns.status")}</Table.Th>
            <Table.Th></Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {users.data?.map((u) => (
            <Table.Tr key={u.id}>
              <Table.Td>{u.email}</Table.Td>
              <Table.Td>{u.displayName ?? "—"}</Table.Td>
              <Table.Td>{u.municipalityName ?? (u.municipalityId ? u.municipalityId.slice(0, 8) : "—")}</Table.Td>
              <Table.Td>
                <Group gap={4}>
                  {u.roles.map((r) => <Badge key={r} variant="light">{r}</Badge>)}
                </Group>
              </Table.Td>
              <Table.Td>
                <Badge color={u.isLockedOut ? "red" : "green"}>
                  {u.isLockedOut ? t("common.disabled") : t("common.active")}
                </Badge>
              </Table.Td>
              <Table.Td>
                {u.isLockedOut
                  ? <Button size="xs" variant="light" onClick={() => enable.mutate(u.id)}>{t("common.enable")}</Button>
                  : <Button size="xs" variant="light" color="red" onClick={() => disable.mutate(u.id)}>{t("common.disable")}</Button>}
              </Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>

      <Modal opened={opened} onClose={close} title={t("users.newTitle")} size="lg">
        <form onSubmit={form.onSubmit((v) => create.mutate(v))}>
          <Stack>
            <TextInput label={t("users.fields.email")} required autoComplete="off" {...form.getInputProps("email")} />
            <PasswordInput label={t("users.fields.password")} required autoComplete="new-password" {...form.getInputProps("password")} />
            <TextInput label={t("users.fields.displayName")} {...form.getInputProps("displayName")} />
            <Select
              label={t("users.fields.municipality")}
              description={auth.isSystemAdmin ? t("users.fields.municipalityDesc") : undefined}
              data={munOptions}
              clearable={auth.isSystemAdmin}
              disabled={!auth.isSystemAdmin}
              {...form.getInputProps("municipalityId")}
            />
            <MultiSelect
              label={t("users.fields.roles")}
              required
              data={auth.isSystemAdmin ? allRoleOptions : tenantScopedRoleOptions}
              {...form.getInputProps("roles")}
            />
            <Button type="submit" loading={create.isPending}>{t("common.create")}</Button>
          </Stack>
        </form>
      </Modal>
    </>
  );
}
