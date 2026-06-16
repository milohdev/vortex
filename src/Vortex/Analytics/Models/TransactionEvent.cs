namespace Vortex.Analytics;

public record TransactionEvent(
    Guid     TransactionId,
    Guid     TenantId,
    string   TenantSlug,
    Guid     AccountId,
    string   AccountNumber,
    string   TransactionType,
    decimal  Amount,
    string   Currency,
    string   TenantMainCurrency,
    decimal  UserAvgAmount24h,
    int      UserTxCount24h,
    string   UserCurrencies24h,
    int      HourOfDay,
    string   WebhookMessageId,
    string   WebhookChannelId,
    DateTime CreatedAt
);
