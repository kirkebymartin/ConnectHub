using ConnectHub.Database.Enums;

namespace ConnectHub.Core.Dtos;

public record MunicipalityDto(Guid Id, string Name, string Code, string? ContactEmail, bool IsActive);
public record CreateMunicipalityDto(string Name, string Code, string? ContactEmail);

public record ApplicationSystemDto(
    Guid Id,
    string Name,
    string? Description,
    string? Vendor,
    TransportType DefaultTransport,
    AuthMethod DefaultAuthMethod,
    string? DefaultBaseUrl,
    bool IsSystemDefined);

public record CreateApplicationSystemDto(
    string Name,
    string? Description,
    string? Vendor,
    TransportType DefaultTransport,
    AuthMethod DefaultAuthMethod,
    string? DefaultBaseUrl);

public record UpdateApplicationSystemDto(
    string Name,
    string? Description,
    string? Vendor,
    TransportType DefaultTransport,
    AuthMethod DefaultAuthMethod,
    string? DefaultBaseUrl);

public record SftpConfigDto(
    string? Host,
    int? Port,
    string? Path,
    string? Username,
    bool HasPassword,
    bool HasPrivateKey);

/// <summary>Write-only SFTP fields. Blank strings mean "leave unchanged" on update.</summary>
public record SftpConfigInputDto(
    string? Host,
    int? Port,
    string? Path,
    string? Username,
    string? Password,
    string? PrivateKey);

public record ConnectionDto(
    Guid Id,
    Guid MunicipalityId,
    string Name,
    string? Description,
    ConnectionStatus Status,
    Guid SourceApplicationSystemId,
    string SourceApplicationSystemName,
    TransportType SourceTransport,
    Guid? SourceApiClientId,
    string? SourceApiClientName,
    Guid TargetApplicationSystemId,
    string TargetApplicationSystemName,
    TransportType TargetTransport,
    string? TargetBaseUrl,
    Guid? TargetApiClientId,
    string? TargetApiClientName,
    string? TargetTokenUrl,
    SftpConfigDto? TargetSftp,
    Guid? PricingPlanId,
    string? PricingPlanName,
    BillingPeriod BillingPeriod,
    int FlowCount);

public record CreateConnectionDto(
    Guid MunicipalityId,
    string Name,
    string? Description,
    Guid SourceApplicationSystemId,
    TransportType SourceTransport,
    Guid? SourceApiClientId,
    Guid TargetApplicationSystemId,
    TransportType TargetTransport,
    string? TargetBaseUrl,
    Guid? TargetApiClientId,
    string? TargetTokenUrl,
    SftpConfigInputDto? TargetSftp,
    Guid? PricingPlanId,
    BillingPeriod BillingPeriod);

public record UpdateConnectionDto(
    string Name,
    string? Description,
    Guid SourceApplicationSystemId,
    TransportType SourceTransport,
    Guid? SourceApiClientId,
    Guid TargetApplicationSystemId,
    TransportType TargetTransport,
    string? TargetBaseUrl,
    Guid? TargetApiClientId,
    string? TargetTokenUrl,
    SftpConfigInputDto? TargetSftp,
    Guid? PricingPlanId,
    BillingPeriod BillingPeriod);

// --- Pricing plans -------------------------------------------------------
public record PricingPlanDto(
    Guid Id,
    string Name,
    string? Description,
    long MinTransfers,
    long? MaxTransfers,
    decimal MonthlyPrice,
    decimal YearlyPrice,
    string Currency,
    bool IsActive,
    int ConnectionCount);

public record CreatePricingPlanDto(
    string Name,
    string? Description,
    long MinTransfers,
    long? MaxTransfers,
    decimal MonthlyPrice,
    decimal YearlyPrice,
    string Currency);

public record UpdatePricingPlanDto(
    string Name,
    string? Description,
    long MinTransfers,
    long? MaxTransfers,
    decimal MonthlyPrice,
    decimal YearlyPrice,
    string Currency,
    bool IsActive);

// --- Billing overview ----------------------------------------------------
public record ConnectionBillingDto(
    Guid ConnectionId,
    string ConnectionName,
    ConnectionStatus Status,
    Guid? PricingPlanId,
    string? PricingPlanName,
    long? TierMinTransfers,
    long? TierMaxTransfers,
    BillingPeriod BillingPeriod,
    decimal? PeriodPrice,
    string? Currency,
    long CurrentPeriodTransfers,
    bool IsOverLimit);

public record MunicipalityBillingDto(
    Guid MunicipalityId,
    string MunicipalityName,
    int TotalConnections,
    decimal TotalMonthlyPrice,
    decimal TotalYearlyPrice,
    string Currency,
    ConnectionBillingDto[] Connections);

public record BillingOverviewDto(
    DateTimeOffset GeneratedAt,
    decimal TotalMonthlyPrice,
    decimal TotalYearlyPrice,
    string Currency,
    MunicipalityBillingDto[] Municipalities);

// --- Payment methods ----------------------------------------------------
public record PaymentMethodDto(
    Guid Id,
    Guid MunicipalityId,
    PaymentMethodType Type,
    string? InvoiceEmail,
    string? InvoiceAddress,
    string? InvoiceReference,
    string? CardHolderName,
    string? CardLast4,
    int? CardExpiryMonth,
    int? CardExpiryYear,
    string? BankRegistration,
    string? BankAccount);

public record UpsertPaymentMethodDto(
    PaymentMethodType Type,
    string? InvoiceEmail,
    string? InvoiceAddress,
    string? InvoiceReference,
    string? CardHolderName,
    string? CardLast4,
    int? CardExpiryMonth,
    int? CardExpiryYear,
    string? BankRegistration,
    string? BankAccount);

// --- Invoices -----------------------------------------------------------
public record InvoiceLineDto(
    Guid Id,
    Guid? ConnectionId,
    string Description,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    string Currency);

public record InvoiceDto(
    Guid Id,
    Guid MunicipalityId,
    string MunicipalityName,
    string InvoiceNumber,
    DateTimeOffset IssuedAt,
    DateTimeOffset DueAt,
    DateTimeOffset? SentAt,
    DateTimeOffset? PaidAt,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd,
    BillingPeriod BillingPeriod,
    InvoiceStatus Status,
    decimal Subtotal,
    decimal VatRate,
    decimal VatAmount,
    decimal Total,
    string Currency,
    PaymentMethodType PaymentMethodType,
    string? DeliveryNote,
    InvoiceLineDto[] Lines);

public record InvoiceSummaryDto(
    Guid Id,
    Guid MunicipalityId,
    string MunicipalityName,
    string InvoiceNumber,
    DateTimeOffset IssuedAt,
    DateTimeOffset DueAt,
    DateTimeOffset? PaidAt,
    BillingPeriod BillingPeriod,
    InvoiceStatus Status,
    decimal Total,
    string Currency);

public record GenerateInvoiceDto(
    Guid MunicipalityId,
    BillingPeriod BillingPeriod,
    DateTimeOffset? PeriodStart,
    DateTimeOffset? PeriodEnd);

public record IntegrationFlowDto(
    Guid Id,
    Guid ConnectionId,
    string Name,
    string SourcePath,
    string SourceMethod,
    string TargetPath,
    string TargetMethod,
    string? TransformJson,
    bool IsEnabled);

public record CreateIntegrationFlowDto(
    Guid ConnectionId,
    string Name,
    string SourcePath,
    string SourceMethod,
    string TargetPath,
    string TargetMethod,
    string? TransformJson,
    bool IsEnabled);

public record UpdateIntegrationFlowDto(
    string Name,
    string SourcePath,
    string SourceMethod,
    string TargetPath,
    string TargetMethod,
    string? TransformJson,
    bool IsEnabled);

public record CurrentUserDto(
    Guid Id,
    string UserName,
    string Email,
    string? DisplayName,
    Guid? MunicipalityId,
    string? MunicipalityName,
    string[] Roles);

public record UserDto(
    Guid Id,
    string UserName,
    string Email,
    string? DisplayName,
    Guid? MunicipalityId,
    string? MunicipalityName,
    string[] Roles,
    bool IsLockedOut);

public record CreateUserDto(
    string Email,
    string Password,
    string? DisplayName,
    Guid? MunicipalityId,
    string[] Roles);

public record UpdateUserRolesDto(string[] Roles);
public record ResetUserPasswordDto(string NewPassword);

public record ConnectionStatsDto(
    Guid ConnectionId,
    string ConnectionName,
    int Total,
    int Success,
    int Failed);

public record MunicipalityStatsDto(
    Guid MunicipalityId,
    string MunicipalityName,
    int TotalTransfers,
    ConnectionStatsDto[] TopConnections);

public record TopConnectionsStatsDto(
    int WindowDays,
    MunicipalityStatsDto[] Groups);

public record TokenRequestDto(string GrantType, string ClientId, string ClientSecret, string? Scope);
public record TokenResponseDto(string AccessToken, string TokenType, int ExpiresIn, string Scope);
public record IntrospectionResponseDto(
    bool Active,
    string? Sub = null,
    string? MunicipalityId = null,
    string? SystemId = null,
    string[]? Scopes = null,
    long? Iat = null,
    long? Exp = null);

public record ApiClientDto(
    Guid Id,
    Guid MunicipalityId,
    Guid? ApplicationSystemId,
    string ClientId,
    string DisplayName,
    string? AllowedScopes,
    bool IsActive,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset CreatedAt);

public record CreateApiClientDto(
    Guid MunicipalityId,
    Guid? ApplicationSystemId,
    string DisplayName,
    string? AllowedScopes,
    string? ClientId);

public record UpdateApiClientDto(
    string DisplayName,
    Guid? ApplicationSystemId,
    string? AllowedScopes,
    bool IsActive);

public record ApiClientSecretResponseDto(ApiClientDto Client, string ClientSecret);

public record TransferLogDto(
    Guid Id,
    Guid ConnectionId,
    TransferDirection Direction,
    TransferStatus Status,
    int? HttpStatusCode,
    string? SourcePath,
    string? TargetPath,
    long DurationMs,
    string CorrelationId,
    DateTimeOffset CreatedAt,
    string? ErrorMessage);
