import { Button, Group, Modal, Stack, Table, TextInput, Title, Badge } from "@mantine/core";
import { useForm } from "@mantine/form";
import { useDisclosure } from "@mantine/hooks";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { notifications } from "@mantine/notifications";
import { useTranslation } from "react-i18next";
import { api, Municipality } from "../api/client";

export default function MunicipalitiesPage() {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [opened, { open, close }] = useDisclosure(false);
  const form = useForm({ initialValues: { name: "", code: "", contactEmail: "" } });

  const list = useQuery({
    queryKey: ["municipalities"],
    queryFn: async () => (await api.get<Municipality[]>("/api/municipalities")).data
  });

  const create = useMutation({
    mutationFn: async (v: typeof form.values) => (await api.post<Municipality>("/api/municipalities", v)).data,
    onSuccess: () => {
      notifications.show({ message: t("municipalities.createdMessage") });
      qc.invalidateQueries({ queryKey: ["municipalities"] });
      form.reset();
      close();
    }
  });

  return (
    <>
      <Group justify="space-between" mb="md">
        <Title order={2}>{t("municipalities.title")}</Title>
        <Button onClick={open}>{t("municipalities.addButton")}</Button>
      </Group>

      <Table striped withTableBorder>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>{t("municipalities.columns.name")}</Table.Th>
            <Table.Th>{t("municipalities.columns.code")}</Table.Th>
            <Table.Th>{t("municipalities.columns.contact")}</Table.Th>
            <Table.Th>{t("municipalities.columns.status")}</Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {list.data?.map((m) => (
            <Table.Tr key={m.id}>
              <Table.Td>{m.name}</Table.Td>
              <Table.Td>{m.code}</Table.Td>
              <Table.Td>{m.contactEmail}</Table.Td>
              <Table.Td>
                <Badge color={m.isActive ? "green" : "gray"}>
                  {m.isActive ? t("common.active") : t("common.inactive")}
                </Badge>
              </Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>

      <Modal opened={opened} onClose={close} title={t("municipalities.modalTitle")}>
        <form onSubmit={form.onSubmit((v) => create.mutate(v))}>
          <Stack>
            <TextInput label={t("municipalities.fields.name")} required {...form.getInputProps("name")} />
            <TextInput label={t("municipalities.fields.code")} required {...form.getInputProps("code")} />
            <TextInput label={t("municipalities.fields.contactEmail")} type="email" {...form.getInputProps("contactEmail")} />
            <Button type="submit" loading={create.isPending}>{t("common.create")}</Button>
          </Stack>
        </form>
      </Modal>
    </>
  );
}
