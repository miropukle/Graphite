**English** · [Русский](README.ru.md)

# Graphite

**Control for grandMA2**

Control **grandMA2 onPC** from an **Akai APC mini mk2**, a **LAudio Orca PAD48**, or both over one Web Remote connection.

Use the APC to run executors and the Orca to adjust pan, tilt and intensity on the current fixture selection. Each controller has its own button and fader pages. Switching one panel to another page leaves the other panel in place.

Version 2.13 · Windows x64 · C# / Windows Forms · English and Russian

In TEST, click the GRAPHITE logo to open About.

## Akai APC mini mk2

![APC panel with executor pads, B1 keys and nine vertical faders](docs/apc.png)

- Assign 48, 56 or 64 pads to button executors. Reserve the remaining rows for B2 and B3.
- Map nine faders, adjust response curves and use soft pickup where executor feedback is available.
- Save profiles, set up a Shift layer and see executor states on the controller LEDs.

## LAudio Orca PAD48

![Orca panel with eight rotary encoders, pad grid and faders](docs/orca.png)

- Choose an 8×6 grid, 8×5 with B1, 8×4 with B1 and B2, or a custom layout. Each grid retains its individual pad assignments.
- Adjust encoder step size, direction and acceleration. By default, the first four encoders follow the active MA feature.
- Use strike velocity and aftertouch, including polyphonic pressure, to control levels.
- Assign the eight faders to attributes, executors, masters or command templates. Signed limits support ranges such as −270° to +270° for pan.

The screenshots use simulated data. Labels and levels depend on your show.

## Build from source

Use Windows x64 with Windows PowerShell 5.1 or PowerShell 7 and the .NET Framework 4.x compiler at `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. No third-party packages are required.

From the repository root, run these commands in PowerShell.

```powershell
.\build.ps1
.\build\Graphite-2.13.exe
```

Choose a writable folder. The application stores controller profiles next to the executable. Run `.\build.ps1 -Check` to test without MIDI hardware or a console. The checks open temporary windows and save simulated screenshots under `build/check`.

## Connect to onPC

1. Connect the controllers over USB. Enable Web Remote on grandMA2 onPC and prepare a dedicated user with a password.
2. Launch the app without arguments. English is the default. Choose **English** or **Русский** in **Language / Язык**. The app remembers your choice. Select **APC only**, **ORCA only** or **Both**. You can also launch directly with `--apc`, `--orca` or `--both`.
3. Click **MA2 offline** in the top bar. Enter the console IPv4 address, username and password. Use `127.0.0.1` for onPC on the same machine. Click **Save and connect**.
4. Check MIDI input and page assignments in **TEST**. Right-click a control to edit it. For page navigation, choose **Next page** or **Previous page**.
5. Press **F9** to enter **LIVE**. Press it again to return to **TEST**. Both panels share the same mode.

TEST reads MA feedback without sending show control commands. Connecting an Orca can still change its encoder counters via SysEx. Exit normally before unplugging the controller so the app can restore those values. In dual-controller mode, close the main APC window to exit.

## Limitations

- This independent integration uses the grandMA2 Web Remote protocol over unencrypted WebSocket on port 80. Use localhost or a trusted isolated network. Keep the port off the public internet.
- Keyboard shortcuts require the main grandMA2 onPC window to be in the foreground and the matching shortcuts to be enabled.
- Direct commands and masters lack the same feedback as executor levels. Remote control of the Orca pad LEDs has not been confirmed.
- The original build was used with grandMA2 onPC 3.9.61.5, an APC mini mk2 and an Orca PAD48 without H in its serial number. Other Orca revisions may behave differently. Verify your mappings in a test show before live use.

## Settings and portability

Copy the executable, `Profiles/` and `ORCA.json` after closing the application to move your mappings to another PC. Web Remote connection details are protected for the current Windows user in `%LOCALAPPDATA%\Graphite\Connection.bin`. Enter them again on the new PC.

The public build ships without predefined credentials or personal profiles. Keep connection files private. Check logs and profiles for sensitive data before sharing them in an issue.

## Source guide

| File | Purpose |
|---|---|
| `src/Graphite.cs` | Startup, Web Remote, APC MIDI, routing and profiles |
| `src/Akai.cs` | APC panel and button editor |
| `src/Orca.cs` | Orca panel, MIDI input, layouts and pressure handling |
| `src/Center.cs` | Orca encoder counters and SysEx |
| `src/Editor.cs` | Fader and encoder editors |
| `src/Graph.cs` | Graphite controls and drawing |
| `src/Lang.cs` | Language preferences and property translations |
| `src/Keys.cs` | onPC keyboard shortcuts |
| `tests/ORCA-MIDI-map.csv` | Controller message map used by the checks |

## License

Copyright © 2026 MiR©. Distributed under the [GNU General Public License version 3](LICENSE) (GPL-3.0-only), without warranty.

Independent project. Not affiliated with MA Lighting, Akai Professional or LAudio.
