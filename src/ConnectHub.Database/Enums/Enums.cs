namespace ConnectHub.Database.Enums;

public enum TransportType
{
    RestJson = 1,
    WebhookReceive = 2,
    WebhookSend = 3,
    Sftp = 4
}

public enum AuthMethod
{
    None = 0,
    ApiKey = 1,
    BasicAuth = 2,
    OAuth2ClientCredentials = 3,
    Bearer = 4,
    Paseto = 5
}

public enum ConnectionStatus
{
    Draft = 0,
    Active = 1,
    Paused = 2,
    Disabled = 3,
    Error = 4
}

public enum TransferDirection
{
    Inbound = 1,
    Outbound = 2
}

public enum TransferStatus
{
    Pending = 0,
    Success = 1,
    Failed = 2,
    Retrying = 3
}

public enum BillingPeriod
{
    Monthly = 1,
    Yearly = 2
}

public enum PaymentMethodType
{
    Invoice = 1,
    Card = 2,
    BankTransfer = 3
}

public enum InvoiceStatus
{
    Draft = 0,
    Issued = 1,
    Sent = 2,
    Paid = 3,
    Overdue = 4,
    Cancelled = 5
}
