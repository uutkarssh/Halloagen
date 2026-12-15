# Dependency inventory

Runtime dependencies (5 packages — deliberately minimal):

| Package | Version | License | Purpose |
| --- | --- | --- | --- |
| Microsoft.Data.Sqlite | 8.0.34 | Apache-2.0 | Local SQLite storage (ships SQLitePCLraw) |
| FlaUI.Core + FlaUI.UIA3 | 5.0.0 | MIT | Windows UI Automation wrapper (UIA3 COM) |
| System.Speech | 8.0.0 | MIT | Local TTS + push-to-talk STT (Windows) |
| CommunityToolkit.Mvvm | 8.2.2 | MIT | ObservableObject/RelayCommand source generators for the UI |

Framework references: Microsoft.WindowsDesktop.App (WPF, .NET 8, part of the self-contained publish).

Test-only:

| Package | Version | License |
| --- | --- | --- |
| xunit | 2.9.3 | Apache-2.0 |
| xunit.runner.visualstudio | 2.8.2 | Apache-2.0 |
| Microsoft.NET.Test.Sdk | 17.13.0 | MIT |

Build-time only: Inno Setup 6 (installed by the release workflow on the CI runner; not distributed).

Inspiration/attribution: [Freefall](https://github.com/walidboulanouar/freefall) (MIT) — architecture
concepts (provider independence, safety gate, mode ladder). No Freefall code is included in this
repository; it is Swift/Python/macOS and this project is an independent C#/WPF implementation.

Halloagen itself is MIT (see LICENSE).
