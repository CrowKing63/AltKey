namespace AltKey.ViewModels;

public sealed class ScanTargetVm
{
    public required string AccessibleName { get; init; }

    public required Action Activate { get; init; }

    public required Action<bool> SetScanFocused { get; init; }

    public required string DisplayText { get; init; }

    public required string Kind { get; init; }
}
