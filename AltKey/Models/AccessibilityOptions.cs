namespace AltKey.Models;

public enum KeyboardA11yNavigationScope
{
    KeysOnly,
    KeysAndSuggestions,
    AllControls
}

public enum SwitchScanAnnounceMode
{
    Off,
    SelectionOnly,
    EveryMove
}

public enum A11yFocusOwner
{
    None,
    KeyboardNavigation,
    SwitchScan
}
