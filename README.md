# Flick Explorer

Copy or move selected files between two Windows File Explorer windows with a slingshot-style mouse gesture. The animated file icon bounces off screen edges; a miss leaves the files where they are.

## Requirements

- Windows 11 (64-bit) and the .NET 8 Desktop Runtime.
- The .NET 8 SDK to build from source. The app uses C# and WPF with no third-party package dependencies.

## Build and run

In PowerShell:

    dotnet build -c Release
    .\bin\Release\net8.0-windows\ExplorerFlick.exe

The app UI is currently in Russian. Click the enable button, then open two separate File Explorer windows showing different local folders.

1. Select the files in the source window.
2. Hold **Alt** and the left mouse button to copy, or **Alt + Shift** and the left mouse button to move.
3. Pull away from the destination like a slingshot, then release the mouse button first. Press **Esc** to cancel during the gesture or flight.

The app handles regular local files, not folders, network paths, or reparse points. It does not overwrite existing files; name conflicts receive a numbered suffix. It uses a local mouse hook only while enabled and does not send files over the network. Close the app to turn it off.

## Self-test

The self-test checks gesture geometry, ricochets and copy/move behavior using temporary test files; it does not exercise the interactive File Explorer gesture.

    $result = Join-Path $env:TEMP ('flick-explorer-selftest-' + [guid]::NewGuid().ToString('N') + '.txt')
    $p = Start-Process .\bin\Release\net8.0-windows\ExplorerFlick.exe -ArgumentList @('--selftest', ('"' + $result + '"')) -PassThru -Wait
    Get-Content -LiteralPath $result
    if ($p.ExitCode -ne 0) { throw 'Flick Explorer self-test failed' }

## License

[MIT](LICENSE).
