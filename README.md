# Flick Explorer

**Flick files from one File Explorer window to another.**

Flick Explorer is a small Windows utility that turns copy and move into a mouse gesture. Pull back like a slingshot, release, and watch a file icon travel across the screen. The operation runs only if the icon hits an eligible File Explorer window.

<p align="center">
  <img src="docs/flick-gesture.svg" width="780" alt="Flick Explorer gesture: pull the selected file away from the target window, then release to send it along an arc.">
</p>

[Quick start](#quick-start) · [Controls](#controls) · [Build from source](#build-from-source) · [Troubleshooting](#troubleshooting)

## Quick start

1. Build and launch the app using the instructions below, then select **Enable**.
2. Open **two separate File Explorer windows** showing different local folders. Leave part of the destination window visible.
3. In the source window, select one or more files. Hold <kbd>Alt</kbd>, then press and hold the left mouse button inside that window.
4. Pull the mouse **away from the destination**. Release the mouse button before releasing <kbd>Alt</kbd>. More pull gives the icon more speed; it can bounce off the edge of the screen.

Start with a **copy** of a disposable file while you get a feel for the gesture.

## Controls

| Gesture | Result |
| --- | --- |
| <kbd>Alt</kbd> + left mouse button | Copy the selected files. |
| <kbd>Alt</kbd> + <kbd>Shift</kbd> + left mouse button | Move the selected files. Hold both keys until you release the mouse button. |
| <kbd>Esc</kbd> | Cancel during aiming or flight, before the file operation begins. |
| **Disable** or close Flick Explorer | Turn off the gesture and release the mouse hook. |

### What happens to your files?

- A miss or cancellation before impact leaves your files unchanged.
- Existing files are never overwritten. A collision produces a name such as `report (2).txt`.
- The source selection is checked again on release; the destination is checked again on impact.
- Only up to 50 regular files in a local folder are supported. Folders, network paths and reparse points are excluded.
- Flick Explorer uses Windows APIs to read the selection and perform the operation locally. It does not upload files or require administrator access.

## Build from source

**Requirements:** 64-bit Windows 11 and the [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0). If you run a framework-dependent build on a PC without the SDK, install the **.NET 8 Desktop Runtime**.

```powershell
git clone https://github.com/MilliganCo/flick-explorer.git
cd flick-explorer
dotnet build -c Release
.\bin\Release\net8.0-windows\ExplorerFlick.exe
```

The app is written in C# and WPF and has no third-party package dependencies.

## Troubleshooting

| What you see | What to check |
| --- | --- |
| No icon appears | Select files first, make the source window active, and hold the modifier keys before pressing the mouse button. |
| The icon flies but nothing happens | Use two separate windows, not two tabs in the same window. Keep the destination visible and showing a different local folder. |
| The gesture cancels on release | Release the mouse button before the modifier keys. Do not switch windows while the icon is in flight. |
| The executable will not start | Check that the **Desktop Runtime**, not just the general .NET runtime, is installed. |

## Development

- [Main.cs](Main.cs) handles the UI and gesture lifecycle. [ShellView.cs](ShellView.cs) reads open Explorer windows and their selection.
- [Ballistics.cs](Ballistics.cs) and [BouncePath.cs](BouncePath.cs) simulate the flight. [Flick.cs](Flick.cs) handles copy, move and name collisions.
- [Tests.cs](Tests.cs) contains the built-in checks. They use temporary files and cover gesture geometry, bounces, Unicode file names, and collision handling. The interactive Explorer gesture is separate.

Run the self-test after building:

```powershell
$result = Join-Path $env:TEMP ('flick-selftest-' + [guid]::NewGuid().ToString('N') + '.txt')
$p = Start-Process .\bin\Release\net8.0-windows\ExplorerFlick.exe `
    -ArgumentList @('--selftest', ('"' + $result + '"')) -PassThru -Wait
Get-Content -LiteralPath $result
if ($p.ExitCode -ne 0) { throw 'Flick Explorer self-test failed' }
```

## License

[MIT](LICENSE)
