namespace Vortex.DTOs.Response.Platform;

public class CreateTenantResponse
{
    public TenantInfo Tenant  { get; set; } = default!;
    public AdminInfo  Admin   { get; set; } = default!;
    public string     Message { get; set; } = string.Empty;
}

public class TenantInfo
{
    public Guid   Id           { get; set; }
    public string Name         { get; set; } = string.Empty;
    public string Slug         { get; set; } = string.Empty;
    public string MainCurrency { get; set; } = string.Empty;
    public bool   IsActive     { get; set; }
}

public class AdminInfo
{
    public Guid   Id        { get; set; }
    public string Email     { get; set; } = string.Empty;
    public string FirstName       { get; set; } = string.Empty;
    public string LastName        { get; set; } = string.Empty;
    public string DocumentNumber  { get; set; } = string.Empty;
}
