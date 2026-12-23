<div align="center">

# CursorFlow

**Make the pointer feel alive.**

Fluid, expressive cursor animations for Windows 11.

**Open-source application code · [MIT License](LICENSE)**

[**Download for Windows**](https://github.com/oaougly/CursorFlow/releases/download/2026.12.23/CursorFlow.exe) · [Releases](https://github.com/oaougly/CursorFlow/releases) · [Full demo](https://github.com/oaougly/CursorFlow/releases/download/2026.12.23/CursorFlow-Morph.mp4)

</div>

https://github.com/user-attachments/assets/d26a24fb-204c-4aa3-8e99-54c8fefe5340

---

## Motion, refined.

CursorFlow brings fluid movement and tactile feedback to your existing cursor theme. The pointer remains precise: the actual click hotspot does not move when the silhouette bends.

| Feature | What you feel |
| :--- | :--- |
| **DRIFT** | Subtle inertia: the pointer's body flexes as it moves, then settles naturally. No trails or duplicate cursors. |
| **FLOW** | Smooth transitions between arrows, link hands, text pointers, resize cursors and other supported system shapes. |
| **PRESS** | A short, springy compression on left-click with a natural rebound, adapted to each cursor shape. |
| **GRIP** | A closed hand that appears when dragging supported windows or files, then smoothly releases. |

## ANTIVIRUS
### Why might antivirus software flag CursorFlow?

CursorFlow interacts directly with Windows to animate system cursors and provide smooth, responsive visual effects.

To achieve this, the application:
- Monitors mouse movement and button presses.
- Temporarily modifies system cursor appearances.
- Runs a background recovery process to restore the original cursors if the application unexpectedly closes.
- Supports optional automatic startup with Windows.

Some antivirus programs may interpret these behaviors as suspicious because similar techniques are also used by certain types of malware.

Additionally, CursorFlow is currently **not digitally signed**, which may trigger Microsoft SmartScreen warnings due to an unrecognized publisher or limited application reputation.

I have submitted the program to Microsoft Security Intelligence for testing and to resolve the false positive detection. Currently, the file is under review (status: Pending). I will keep you updated once they finish the analysis and whitelist it.

These factors can result in false-positive detections. However, any security warning should be reviewed carefully, and the application should only be downloaded from a trusted source.
## Get started

1. Download **CursorFlow.exe** from [Releases](https://github.com/oaougly/CursorFlow/releases/latest).
2. Exit any older cursor animation utilities before launching it.
3. Run the executable normally. Manage the effects from its tray icon.

## Recommended cursor theme

For the best experience, use a custom cursor theme rather than the default Windows pointers. **macOS Tahoe cursors** are especially recommended for the most cohesive visual integration and compatibility with CursorFlow's animations. Other custom themes can also work; individual cursor shapes and animated formats may vary in compatibility.

CursorFlow preserves your selected theme instead of installing its own. Effects are designed to be suspended in fullscreen and borderless fullscreen windows. App-drawn, hidden or unsupported cursors may be skipped. Fullscreen detection and compatibility depend on the application.

## Source code & building

The application code is open source under the [MIT License](LICENSE). Inspect [Flow.cs](Flow.cs) for the cursor effects, tray utility and recovery logic, or [FlowStand.cs](FlowStand.cs) for the optional test window.

On Windows 11 x64, close any running CursorFlow instance and run `build.cmd` using the system .NET Framework 4.x compiler. The output is `Flow.exe`; rename it to `CursorFlow.exe` for distribution. Run `Flow.exe --check` with CursorFlow closed to write a diagnostic report to `check.txt`. Run `build-stand.cmd` to compile the optional test window. See [README.txt](README.txt) for more details.

The bundled cursor artwork (`closedhand.xcur`) and demo media are not covered by the MIT license. Their separate rights are not granted here.

---

<div align="center">

**FULL VIBECODED**

In collaboration with GPT-6.3 Astra & Dot.

</div>
