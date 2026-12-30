# KeyboardFixer

A small Windows tool that converts text typed on the wrong keyboard layout.
Select the text, press a shortcut, and the selection is replaced with the text that the same keys would have produced on the other layout.

Example: `lk d; fvkhli ;,]; fvhd ,dkn,c ldo,hil` → `من یک برنامه کوچک برای ویندوز میخواهم`

## Features

- Works with any keyboard layouts installed in Windows (layout maps are read from Windows, not hard-coded).
- Multiple shortcuts, each either:
  - **Two-way:** between two layouts, direction detected automatically.
  - **One-way:** any text converted into a target layout.
- Optional digit conversion (Persian ↔ Latin digits).
- Optional keyboard layout switch after conversion.
- Start with Windows (per user, via the Run registry key).
- Light and dark theme, Persian and English UI.
- Clipboard is backed up and restored.

## Requirements

- Windows 10 or 11
- .NET Framework 4.8 (already included in Windows 10/11)

No installer or extra runtime is needed.

## Build

Requires the .NET SDK (any version that can build `net48` WinForms projects) on Windows, or the .NET SDK with `Microsoft.NETFramework.ReferenceAssemblies` on other systems.

```
dotnet build -c Release
```

The output is `bin\Release\net48\KeyboardFixer.exe`.

## Settings

Settings are stored in `%APPDATA%\KeyboardFixer\settings.ini`.

## Notes

- The hotkeys do not work inside windows that run as administrator, unless KeyboardFixer is also run as administrator.
- The executable is not code-signed, so Windows SmartScreen may show a warning on first run.

## License

Not specified yet. Add a LICENSE file before publishing.
