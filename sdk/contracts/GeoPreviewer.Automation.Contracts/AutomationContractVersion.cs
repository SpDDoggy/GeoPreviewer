namespace GeoPreviewer.Automation.Contracts;

/// <summary>Major.Minor version of the stable GeoPreviewer automation host contract.</summary>
public readonly record struct AutomationContractVersion(int Major, int Minor)
{
    public static AutomationContractVersion Current => new(1, 0);

    /// <summary>
    /// Host is compatible with a required client version when major versions match
    /// and the host minor version is greater than or equal to the client minor version.
    /// </summary>
    public bool IsCompatibleWith(AutomationContractVersion requiredByClient) =>
        Major == requiredByClient.Major && Minor >= requiredByClient.Minor;

    public override string ToString() => $"{Major}.{Minor}";
}
