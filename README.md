# WebSiteMonitor

WebSiteMonitor is a Windows system-tray application that checks configured websites and notifies you when a site becomes unavailable or recovers. It is built with Windows Forms and targets `net11.0-windows`.

## Features

- Monitor multiple HTTP and HTTPS URLs on a configurable interval (60 seconds by default).
- Retry a failed check once after 30 seconds before reporting an outage.
- Show desktop notifications when a website becomes unavailable and when it recovers, including the downtime duration.
- Optionally send outage and recovery email alerts through a configured SMTP account.
- View each website's latest check state and time in the status window.
- Optionally start the app and monitoring when the current Windows user signs in.
- Store settings under the current user's local application data; SMTP credentials are protected with Windows DPAPI for that user.

## Requirements

- Windows, to run the Windows Forms application.
- The .NET 11 SDK to build, test, run, or publish the solution.
- To build the MSI, the .NET SDK must be able to restore the WiX Toolset SDK referenced by the installer project.

## Use the application

1. Start WebSiteMonitor. It runs in the system tray.
2. Right-click the tray icon and choose **Settings...**.
3. Add one HTTP or HTTPS URL per line and choose a check interval in seconds. The default is 60 seconds.
4. Optionally configure SMTP server, port, SSL/TLS, login, password, and alert recipient to enable email alerts. Desktop notifications do not require SMTP settings.
5. Save, then choose **Start monitoring** from the tray menu. If monitoring is already active, saving settings restarts it with the updated configuration.

Left-click the tray icon to open the status window. Use **Stop monitoring** to pause checks, or **Exit** to stop monitoring and close the app. The startup option in Settings registers the app to run for the current Windows user and starts monitoring automatically at sign-in.

A website must return an HTTP success status to be considered reachable. After a failed request, the app retries once after 30 seconds; two failed checks cause an outage notification. A later successful check triggers a recovery notification. Each website is checked on every configured monitoring cycle.

Settings are saved to `%LOCALAPPDATA%\WebSiteMonitor\settings.json`. SMTP username and password are protected using Windows DPAPI for the current user, so the protected credentials are not available when the settings file is used under a different Windows account.

## Build and test

Run these commands from the repository root in PowerShell:

```powershell
dotnet restore WebSiteMonitor.slnx
dotnet build WebSiteMonitor.slnx --configuration Release
dotnet test WebSiteMonitor.slnx --configuration Release
```

Run the application during development on Windows with:

```powershell
dotnet run --project WebSiteMonitor\WebSiteMonitor.csproj
```

## Publish for Windows x64

The `FolderProfile` publishes a self-contained, single-file `win-x64` build. Use:

```powershell
dotnet publish WebSiteMonitor\WebSiteMonitor.csproj --configuration Release -p:PublishProfile=FolderProfile
```

The publish output is `WebSiteMonitor\bin\Release\net11.0-windows\win-x64\publish\`.

## Build the MSI installer

The installer is a separate WiX project and is not included in `WebSiteMonitor.slnx`. Build it independently:

```powershell
dotnet build WebSiteMonitor.Installer\WebSiteMonitor.Installer.wixproj --configuration Release
```

The installer build publishes the app as self-contained `win-x64` before packaging it into an x64 MSI. The package installs under Program Files and adds a Start Menu shortcut.

## Repository layout

- `WebSiteMonitor/` — Windows Forms tray application, monitoring services, settings, and publish profile.
- `WebSiteMonitor.Tests/` — automated tests for the application.
- `WebSiteMonitor.Installer/` — WiX project and package definition for the Windows installer.
- `WebSiteMonitor.slnx` — solution containing the application and test projects; the installer is built separately.
