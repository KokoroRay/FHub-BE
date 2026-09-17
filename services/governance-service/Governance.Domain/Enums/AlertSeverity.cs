namespace Governance.Domain.Enums;

public static class AlertSeverity
{
    public const string Info = "Info";
    public const string Warning = "Warning";
    public const string Critical = "Critical";
    public const string Maintenance = "Maintenance";

    public static bool IsValid(string severity) =>
        severity is Info or Warning or Critical or Maintenance;
}
