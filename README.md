<p align="center">
  <img src="assets/social-preview.png" alt="SAVITAR Display Control — Windows monitor control" width="940">
</p>

# SAVITAR Display Control

A lightweight, portable Windows utility for switching monitor inputs and adjusting supported hardware settings using DDC/CI. Manage multiple displays from one dashboard, without repeatedly reaching for the monitor's physical controls.

**[Download V1.0.2 for Windows](https://github.com/Savigawd/Savitar-Display-Control/releases/download/v1.0.2/SAVITAR-Display-Control-v1.0.2-Windows.zip)** · [View all releases](https://github.com/Savigawd/Savitar-Display-Control/releases) · [Report a problem](https://github.com/Savigawd/Savitar-Display-Control/issues)
## App Preview

![SAVITAR Display Control Dashboard](assets/dashboard.png)
## Features

| | |
|---|---|
| **Input switching** | Select HDMI, DisplayPort, DVI, VGA or another input reported by a compatible monitor. Manually add known input codes when the monitor does not list its ports. |
| **Multiple displays** | Discover connected screens, identify them visually, and select the intended monitor. |
| **Custom names** | Rename displays and input sources, such as Gaming PC, Laptop or Work Monitor. |
| **Picture controls** | Adjust supported brightness, contrast and monitor speaker volume. |
| **Picture presets** | Save and recall named settings for individual displays. |
| **System tray** | Quickly select a display and switch to an available input. |
| **Diagnostics** | Inspect detected capabilities and copy a privacy-conscious diagnostic summary. |
| **Portable and local** | No installer, account, administrator privileges, network service or telemetry required. |

## Download and run

1. Open [Releases](https://github.com/Savigawd/Savitar-Display-Control/releases/tag/v1.0.2) and download the Windows ZIP.
2. Extract the archive to a folder.
3. Run **SAVITAR Display Control.exe**.
4. Select a monitor in the sidebar. Use **Identify** if you are unsure which physical screen the entry represents.
5. Select an input and click **Switch input**, or change a supported slider and click **Apply**.

The executable is not digitally signed in this release. Windows may display an unsigned-app warning. Source code and a SHA-256 checksum are provided for verification.

## How to use

- **Rename display:** enter a recognizable label for the selected monitor.
- **Rename port:** give an input a nickname such as Laptop or Gaming PC.
- **Add input:** add a known physical input if your monitor does not advertise its full input list. Manual inputs must be confirmed before use.
- **Picture & sound:** move a slider, then Apply. Unavailable settings are disabled.
- **Picture presets:** Save current settings to create a named preset; select it and Apply preset to restore those supported settings.
- **Minimize to tray:** right-click the SAVITAR icon in the Windows notification area to select a display and its input.
- **Refresh:** re-detect displays and read current capabilities.
- **Copy diagnostics:** copy model names and control availability without device serial numbers or Windows monitor interface paths.

## Compatibility and limitations

- Target platform: Windows 10 or Windows 11 with the built-in .NET Framework.
- Hardware control requires **DDC/CI** support; enable it in the monitor's on-screen menu where available.
- Some monitor models, HDR modes, adapters, docks, drivers and operating system configurations restrict DDC/CI features.
- Not every monitor supports input switching, brightness, contrast or volume. The application enables controls that can be queried or otherwise validated; a successful read does not guarantee a successful write.
- A monitor may disconnect DDC/CI communication from an inactive input. If switching back does not work from the original PC, switch using the monitor's physical menu or use this application on the computer whose input is currently active.
- Built-in laptop panels, virtual displays and ambiguous mirrored display groups may not be controllable.

See [compatibility notes](docs/COMPATIBILITY.md) for the initial read-only hardware validation.

## Privacy and safety

The application makes local Windows monitor API calls. It does not contact a cloud API, request credentials, collect telemetry, change refresh rates or modify display resolution. The optional developer-contact buttons open external profiles only when clicked. It reads monitor settings when launched; hardware commands are issued only through explicit user actions.

Custom names, manual inputs and presets are stored locally at:

```text
%LOCALAPPDATA%\SAVITAR\Display Control\settings.xml
```

This file is not part of the repository.

## Build from source

The project uses C# and Windows Forms, with no third-party dependencies.

From a Windows PowerShell terminal at the project root:

```powershell
.\build.ps1 -RunTests
```

The output is placed in the `build` folder. See [build instructions](docs/BUILD.md) for icon generation, checksums and read-only diagnostics.

## Project status

**V1.0.2 — initial beta.** The automated test suite and monitor discovery/readback were validated on a Windows multi-display setup. Compatibility varies by monitor model; write behavior and additional hardware configurations need wider testing.

Feedback and compatibility reports are welcome through [GitHub Issues](https://github.com/Savigawd/Savitar-Display-Control/issues).

## Contact the developer

<p>
  <a href="https://discord.com/users/271775674690174976"><img src="https://img.shields.io/badge/Discord-5865F2?style=for-the-badge&amp;logo=discord&amp;logoColor=white" alt="Discord"></a>
  <a href="https://github.com/Savigawd"><img src="https://img.shields.io/badge/GitHub-181717?style=for-the-badge&amp;logo=github&amp;logoColor=white" alt="GitHub"></a>
  <a href="https://www.instagram.com/Savigawd/"><img src="https://img.shields.io/badge/Instagram-E4405F?style=for-the-badge&amp;logo=instagram&amp;logoColor=white" alt="Instagram"></a>
</p>

The application also includes these direct developer-contact buttons in its sidebar.

[Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)


## License

Copyright (C) 2026 SAVITAR.

The original software source code is provided under the GNU General Public License version 3 only (**GPL-3.0-only**). See [LICENSE](LICENSE) for the complete license terms. The software is provided without warranty, as described in the license.

The SAVITAR name, circular logo, application icon, and social-preview artwork are separate branding assets. See [BRANDING.md](BRANDING.md).

The corresponding source for the Windows release is available from the [v1.0.2 release](https://github.com/Savigawd/Savitar-Display-Control/releases/tag/v1.0.2) and its tagged source archive.
