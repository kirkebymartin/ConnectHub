import axios from "axios";
import { getStoredAccessToken } from "../auth/AuthContext";

const base = import.meta.env.VITE_API_BASE ?? "";

export const api = axios.create({ baseURL: base });

api.interceptors.request.use((config) => {
  const token = getStoredAccessToken();
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

export type Municipality = {
  id: string; name: string; code: string; contactEmail?: string; isActive: boolean;
};

export type ApplicationSystem = {
  id: string; name: string; description?: string; vendor?: string;
  defaultTransport: number; defaultAuthMethod: number;
  defaultBaseUrl?: string; isSystemDefined: boolean;
};

export type Connection = {
  id: string; municipalityId: string; name: string; description?: string;
  status: number;
  sourceApplicationSystemId: string; sourceApplicationSystemName: string; sourceTransport: number;
  sourceApiClientId?: string; sourceApiClientName?: string;
  targetApplicationSystemId: string; targetApplicationSystemName: string; targetTransport: number;
  targetBaseUrl?: string;
  targetApiClientId?: string; targetApiClientName?: string;
  targetTokenUrl?: string;
  targetSftp?: SftpConfig;
  pricingPlanId?: string; pricingPlanName?: string;
  billingPeriod: number; // 1 = Monthly, 2 = Yearly
  flowCount: number;
};

export type PricingPlan = {
  id: string; name: string; description?: string;
  minTransfers: number; maxTransfers?: number;
  monthlyPrice: number; yearlyPrice: number;
  currency: string; isActive: boolean;
  connectionCount: number;
};

export type ConnectionBilling = {
  connectionId: string; connectionName: string; status: number;
  pricingPlanId?: string; pricingPlanName?: string;
  tierMinTransfers?: number; tierMaxTransfers?: number;
  billingPeriod: number;
  periodPrice?: number; currency?: string;
  currentPeriodTransfers: number; isOverLimit: boolean;
};

export type MunicipalityBilling = {
  municipalityId: string; municipalityName: string;
  totalConnections: number;
  totalMonthlyPrice: number; totalYearlyPrice: number;
  currency: string;
  connections: ConnectionBilling[];
};

export type BillingOverview = {
  generatedAt: string;
  totalMonthlyPrice: number; totalYearlyPrice: number;
  currency: string;
  municipalities: MunicipalityBilling[];
};

export const BillingPeriod = { Monthly: 1, Yearly: 2 } as const;

export const PaymentMethodType = { Invoice: 1, Card: 2, BankTransfer: 3 } as const;
export const InvoiceStatus = {
  Draft: 0, Issued: 1, Sent: 2, Paid: 3, Overdue: 4, Cancelled: 5
} as const;

export type PaymentMethod = {
  id: string; municipalityId: string;
  type: number;
  invoiceEmail?: string; invoiceAddress?: string; invoiceReference?: string;
  cardHolderName?: string; cardLast4?: string;
  cardExpiryMonth?: number; cardExpiryYear?: number;
  bankRegistration?: string; bankAccount?: string;
};

export type InvoiceLine = {
  id: string; connectionId?: string;
  description: string; quantity: number;
  unitPrice: number; lineTotal: number; currency: string;
};

export type Invoice = {
  id: string; municipalityId: string; municipalityName: string;
  invoiceNumber: string;
  issuedAt: string; dueAt: string; sentAt?: string; paidAt?: string;
  periodStart: string; periodEnd: string;
  billingPeriod: number; status: number;
  subtotal: number; vatRate: number; vatAmount: number; total: number;
  currency: string;
  paymentMethodType: number;
  deliveryNote?: string;
  lines: InvoiceLine[];
};

export type InvoiceSummary = {
  id: string; municipalityId: string; municipalityName: string;
  invoiceNumber: string;
  issuedAt: string; dueAt: string; paidAt?: string;
  billingPeriod: number; status: number;
  total: number; currency: string;
};

export type SftpConfig = {
  host?: string; port?: number; path?: string; username?: string;
  hasPassword: boolean; hasPrivateKey: boolean;
};

export type ApiClientSummary = {
  id: string; municipalityId: string; applicationSystemId?: string;
  clientId: string; displayName: string; isActive: boolean;
};

export const TransportType = { RestJson: 1, WebhookReceive: 2, WebhookSend: 3, Sftp: 4 } as const;
export const AuthMethod = {
  None: 0, ApiKey: 1, BasicAuth: 2, OAuth2ClientCredentials: 3, Bearer: 4, Paseto: 5
} as const;
export const ConnectionStatus = {
  Draft: 0, Active: 1, Paused: 2, Disabled: 3, Error: 4
} as const;

// Translation-key helpers. Pass the result through t() in components:
//   const { t } = useTranslation();
//   t(transportKey(connection.sourceTransport))
export const transportKey = (t: number) => `transport.${t}`;
export const authKey = (a: number) => `auth.${a}`;
export const statusKey = (s: number) => `status.${s}`;
