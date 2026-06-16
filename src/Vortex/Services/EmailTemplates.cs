namespace Vortex.Services;

public static class EmailTemplates
{
    private const string Footer = """
        <div style="background: #f1f5f9; padding: 20px; text-align: center; border-top: 1px solid #e2e8f0;">
            <p style="color: #94a3b8; font-size: 12px; margin: 0;">© 2026 Vortex BankOS — Plataforma Bancaria Multitenant</p>
        </div>
        """;

    private static string Header(string gradient, string title, string subtitle) => $"""
        <div style="background: linear-gradient(135deg, {gradient}); padding: 32px; text-align: center;">
            <h1 style="color: white; margin: 0; font-size: 28px;">🏦 Vortex BankOS</h1>
            <p style="color: rgba(255,255,255,0.8); margin: 8px 0 0; font-size: 14px;">{subtitle}</p>
            <p style="color: white; margin: 8px 0 0; font-size: 20px; font-weight: 600;">{title}</p>
        </div>
        """;

    private static string FinancialTable(params (string label, string value)[] rows)
    {
        var rows_html = string.Join("\n", rows.Select(r =>
            $"""<tr><td style="padding: 10px 12px; color: #64748b; border-bottom: 1px solid #e2e8f0;">{r.label}</td><td style="padding: 10px 12px; color: #1e293b; font-weight: 600; text-align: right; border-bottom: 1px solid #e2e8f0;">{r.value}</td></tr>"""));
        return $"""
            <table style="width: 100%; border-collapse: collapse; margin: 24px 0; background: white; border-radius: 8px; overflow: hidden; border: 1px solid #e2e8f0;">
                {rows_html}
            </table>
            """;
    }

    public static string Welcome(string firstName, string tenantName, string email, string password, string role)
    {
        var isAdmin = role == "Administrador";
        var roleMsg = isAdmin
            ? "Has sido registrado como <strong style=\"color: #dc2626;\">Administrador</strong>. Tienes acceso completo para gestionar cuentas, usuarios y configuraciones del tenant."
            : "Has sido registrado como <strong style=\"color: #2563eb;\">Cliente</strong>. Ya puedes consultar tus cuentas y realizar operaciones financieras.";

        return $"""
            <div style="font-family: 'Segoe UI', Arial, sans-serif; max-width: 600px; margin: 0 auto; background: #f8fafc; border-radius: 12px; overflow: hidden; border: 1px solid #e2e8f0;">
                {Header("#1e40af, #3b82f6", $"¡Bienvenido, {firstName}! 🎉", tenantName)}
                <div style="padding: 32px;">
                    <p style="color: #475569; line-height: 1.6; margin-top: 0;">
                        Tu cuenta ha sido creada exitosamente en <strong>{tenantName}</strong>. {roleMsg}
                    </p>
                    <div style="background: #f1f5f9; border-radius: 8px; padding: 20px; margin: 24px 0; border-left: 4px solid #3b82f6;">
                        <p style="margin: 0 0 12px; color: #64748b; font-size: 12px; text-transform: uppercase; letter-spacing: 1px; font-weight: 600;">Tus credenciales de acceso</p>
                        <table style="width: 100%;">
                            <tr><td style="color: #64748b; padding: 4px 0;">📧 Email:</td><td style="color: #1e293b; font-weight: 600;">{email}</td></tr>
                            <tr><td style="color: #64748b; padding: 4px 0;">🔑 Contraseña:</td><td style="color: #1e293b; font-weight: 600;">{password}</td></tr>
                            <tr><td style="color: #64748b; padding: 4px 0;">🏢 Tenant:</td><td style="color: #1e293b; font-weight: 600;">{tenantName}</td></tr>
                        </table>
                    </div>
                    <p style="color: #ef4444; font-size: 13px;">⚠️ Te recomendamos cambiar tu contraseña después del primer inicio de sesión.</p>
                    <div style="text-align: center; margin: 32px 0;">
                        <a style="background: linear-gradient(135deg, #1e40af, #3b82f6); color: white; padding: 14px 32px; border-radius: 8px; text-decoration: none; font-weight: 600; display: inline-block;">Acceder a mi cuenta →</a>
                    </div>
                </div>
                {Footer}
            </div>
            """;
    }

    public static string Deposit(string firstName, decimal amount, string currency, decimal newBalance) => $"""
        <div style="font-family: 'Segoe UI', Arial, sans-serif; max-width: 600px; margin: 0 auto; background: #f8fafc; border-radius: 12px; overflow: hidden; border: 1px solid #e2e8f0;">
            {Header("#16a34a, #22c55e", "Depósito Recibido ✅", $"Hola, {firstName}")}
            <div style="padding: 32px;">
                <p style="color: #475569; line-height: 1.6; margin-top: 0;">Se ha acreditado un depósito en tu cuenta:</p>
                {FinancialTable(
                    ("💰 Monto depositado", $"{amount:N2} {currency}"),
                    ("📊 Nuevo saldo", $"{newBalance:N2} {currency}")
                )}
            </div>
            {Footer}
        </div>
        """;

    public static string Withdrawal(string firstName, decimal amount, string currency, decimal newBalance) => $"""
        <div style="font-family: 'Segoe UI', Arial, sans-serif; max-width: 600px; margin: 0 auto; background: #f8fafc; border-radius: 12px; overflow: hidden; border: 1px solid #e2e8f0;">
            {Header("#dc2626, #ef4444", "Retiro Realizado 🔴", $"Hola, {firstName}")}
            <div style="padding: 32px;">
                <p style="color: #475569; line-height: 1.6; margin-top: 0;">Se ha procesado un retiro de tu cuenta:</p>
                {FinancialTable(
                    ("💸 Monto retirado", $"{amount:N2} {currency}"),
                    ("📊 Nuevo saldo", $"{newBalance:N2} {currency}")
                )}
            </div>
            {Footer}
        </div>
        """;

    public static string TransferSent(string firstName, decimal amount, string currency, decimal commission, decimal totalDebit, decimal newBalance, string destAccount) => $"""
        <div style="font-family: 'Segoe UI', Arial, sans-serif; max-width: 600px; margin: 0 auto; background: #f8fafc; border-radius: 12px; overflow: hidden; border: 1px solid #e2e8f0;">
            {Header("#1e40af, #3b82f6", "Transferencia Enviada 🔵", $"Hola, {firstName}")}
            <div style="padding: 32px;">
                <p style="color: #475569; line-height: 1.6; margin-top: 0;">Tu transferencia ha sido procesada exitosamente:</p>
                {FinancialTable(
                    ("💰 Monto enviado",    $"{amount:N2} {currency}"),
                    ("📋 Comisión",         $"{commission:N2} {currency}"),
                    ("⚖️ Total debitado",   $"{totalDebit:N2} {currency}"),
                    ("🏦 Cuenta destino",   destAccount),
                    ("📊 Nuevo saldo",      $"{newBalance:N2} {currency}")
                )}
            </div>
            {Footer}
        </div>
        """;

    public static string CrossTenantTransferSent(string firstName, decimal amount, string currency, decimal commission, decimal totalDebit, decimal newBalance, string destAccount, string destBankName) => $"""
        <div style="font-family: 'Segoe UI', Arial, sans-serif; max-width: 600px; margin: 0 auto; background: #f8fafc; border-radius: 12px; overflow: hidden; border: 1px solid #e2e8f0;">
            {Header("#7c3aed, #a855f7", "Transferencia Cross-Tenant Enviada 🌐", $"Hola, {firstName}")}
            <div style="padding: 32px;">
                <p style="color: #475569; line-height: 1.6; margin-top: 0;">Tu transferencia interbancaria ha sido procesada exitosamente:</p>
                {FinancialTable(
                    ("💰 Monto enviado",     $"{amount:N2} {currency}"),
                    ("📋 Comisión",          $"{commission:N2} {currency}"),
                    ("⚖️ Total debitado",    $"{totalDebit:N2} {currency}"),
                    ("🏦 Banco destino",     destBankName),
                    ("💳 Cuenta destino",    destAccount),
                    ("📊 Nuevo saldo",       $"{newBalance:N2} {currency}")
                )}
            </div>
            {Footer}
        </div>
        """;

    public static string CrossTenantTransferReceived(string firstName, decimal amount, string currency, decimal newBalance, string sourceAccount, string sourceBankName) => $"""
        <div style="font-family: 'Segoe UI', Arial, sans-serif; max-width: 600px; margin: 0 auto; background: #f8fafc; border-radius: 12px; overflow: hidden; border: 1px solid #e2e8f0;">
            {Header("#7c3aed, #a855f7", "Transferencia Interbancaria Recibida 🌐", $"Hola, {firstName}")}
            <div style="padding: 32px;">
                <p style="color: #475569; line-height: 1.6; margin-top: 0;">Has recibido una transferencia desde otro banco:</p>
                {FinancialTable(
                    ("💰 Monto recibido",  $"{amount:N2} {currency}"),
                    ("🏦 Banco origen",    sourceBankName),
                    ("💳 Desde cuenta",    sourceAccount),
                    ("📊 Nuevo saldo",     $"{newBalance:N2} {currency}")
                )}
            </div>
            {Footer}
        </div>
        """;

    public static string TransferReceived(string firstName, decimal amount, string currency, decimal newBalance, string sourceAccount) => $"""
        <div style="font-family: 'Segoe UI', Arial, sans-serif; max-width: 600px; margin: 0 auto; background: #f8fafc; border-radius: 12px; overflow: hidden; border: 1px solid #e2e8f0;">
            {Header("#16a34a, #22c55e", "Transferencia Recibida ✅", $"Hola, {firstName}")}
            <div style="padding: 32px;">
                <p style="color: #475569; line-height: 1.6; margin-top: 0;">Has recibido una transferencia en tu cuenta:</p>
                {FinancialTable(
                    ("💰 Monto recibido",  $"{amount:N2} {currency}"),
                    ("🏦 Desde cuenta",    sourceAccount),
                    ("📊 Nuevo saldo",     $"{newBalance:N2} {currency}")
                )}
            </div>
            {Footer}
        </div>
        """;
}
