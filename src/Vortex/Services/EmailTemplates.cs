namespace Vortex.Services;

public static class EmailTemplates
{
    public static string Welcome(string firstName, string tenantName) => $"""
        <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;">
            <h1 style="color: #2563eb;">¡Bienvenido a {tenantName}!</h1>
            <p>Hola {firstName},</p>
            <p>Tu cuenta ha sido creada exitosamente en la plataforma BankOS.</p>
            <p>Ya puedes acceder a tu cuenta y realizar operaciones financieras.</p>
            <hr style="border: 1px solid #e5e7eb;">
            <p style="color: #6b7280; font-size: 12px;">Este es un correo automático de Vortex BankOS.</p>
        </div>
        """;

    public static string Deposit(string firstName, decimal amount, string currency, decimal newBalance) => $"""
        <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;">
            <h1 style="color: #16a34a;">Depósito Recibido</h1>
            <p>Hola {firstName},</p>
            <p>Se ha acreditado un depósito en tu cuenta:</p>
            <table style="width: 100%; border-collapse: collapse; margin: 16px 0;">
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Monto</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{amount:N2} {currency}</td></tr>
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Nuevo saldo</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{newBalance:N2} {currency}</td></tr>
            </table>
            <hr style="border: 1px solid #e5e7eb;">
            <p style="color: #6b7280; font-size: 12px;">Este es un correo automático de Vortex BankOS.</p>
        </div>
        """;

    public static string Withdrawal(string firstName, decimal amount, string currency, decimal newBalance) => $"""
        <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;">
            <h1 style="color: #dc2626;">Retiro Realizado</h1>
            <p>Hola {firstName},</p>
            <p>Se ha procesado un retiro de tu cuenta:</p>
            <table style="width: 100%; border-collapse: collapse; margin: 16px 0;">
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Monto</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{amount:N2} {currency}</td></tr>
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Nuevo saldo</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{newBalance:N2} {currency}</td></tr>
            </table>
            <hr style="border: 1px solid #e5e7eb;">
            <p style="color: #6b7280; font-size: 12px;">Este es un correo automático de Vortex BankOS.</p>
        </div>
        """;

    public static string TransferSent(string firstName, decimal amount, string currency, decimal commission, decimal totalDebit, decimal newBalance, string destAccount) => $"""
        <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;">
            <h1 style="color: #2563eb;">Transferencia Enviada</h1>
            <p>Hola {firstName},</p>
            <p>Tu transferencia ha sido procesada:</p>
            <table style="width: 100%; border-collapse: collapse; margin: 16px 0;">
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Monto</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{amount:N2} {currency}</td></tr>
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Comisión</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{commission:N2} {currency}</td></tr>
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Total debitado</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{totalDebit:N2} {currency}</td></tr>
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Cuenta destino</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{destAccount}</td></tr>
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Nuevo saldo</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{newBalance:N2} {currency}</td></tr>
            </table>
            <hr style="border: 1px solid #e5e7eb;">
            <p style="color: #6b7280; font-size: 12px;">Este es un correo automático de Vortex BankOS.</p>
        </div>
        """;

    public static string TransferReceived(string firstName, decimal amount, string currency, decimal newBalance, string sourceAccount) => $"""
        <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;">
            <h1 style="color: #16a34a;">Transferencia Recibida</h1>
            <p>Hola {firstName},</p>
            <p>Has recibido una transferencia:</p>
            <table style="width: 100%; border-collapse: collapse; margin: 16px 0;">
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Monto</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{amount:N2} {currency}</td></tr>
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Desde cuenta</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{sourceAccount}</td></tr>
                <tr><td style="padding: 8px; border: 1px solid #e5e7eb;"><strong>Nuevo saldo</strong></td><td style="padding: 8px; border: 1px solid #e5e7eb;">{newBalance:N2} {currency}</td></tr>
            </table>
            <hr style="border: 1px solid #e5e7eb;">
            <p style="color: #6b7280; font-size: 12px;">Este es un correo automático de Vortex BankOS.</p>
        </div>
        """;
}
