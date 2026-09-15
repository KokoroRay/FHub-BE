namespace Governance.Domain.Enums;

public static class SanctionType
{
    public const string Mute = "Mute";
    public const string Suspend = "Suspend";
    public const string Warn = "Warn";

    public static bool IsValid(string type) =>
        type is Mute or Suspend or Warn;
}
