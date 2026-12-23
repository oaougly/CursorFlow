CursorFlow 0.4 • Windows 11 x64 prototype

Getting started

If you use older versions of Grip, Flow or FlowGrip, disable their startup options and choose Exit in each tray menu. Extract CursorFlow to a permanent folder. Run CursorFlow.exe as a regular user. Only CursorFlow.exe is required.

Right-click the blue CursorFlow icon in the system tray to open the menu.

• Enabled turns cursor effects on or off.
• Drift — Cursor Inertia controls movement effects for the current session. Drift starts enabled.
• Start with Windows launches CursorFlow when you sign in.
• Log to File records diagnostic events. Logging is off by default.
• Exit restores your cursors and closes CursorFlow.

Cursor effects

Flow animates changes between system cursors. Grip turns a supported cursor into a closed hand when you start dragging a window or file. Each transition takes 135 ms. The closed hand swings around the grab point and settles in about 300 ms.

Drift makes the cursor lean or stretch around its click point during quick movements. It settles smoothly when you stop. The update rate depends on your mouse reports and the refresh rate of the display under the cursor. Drift skips animated system cursors.

All 16 supported system cursor shapes respond to a left click. The press takes 75 ms and the spring return takes 180 ms. The hand bends its finger and moves its palm. The top and bottom of the text cursor move toward each other. Animated cursors return automatically even if you hold the button down. Grip takes priority during a drag.

Compatibility

Grip can replace the system arrow, hand, move and unavailable cursors. File dragging depends on the application. CursorFlow leaves app-drawn cursors alone. Effects stop when the cursor is hidden or unknown. Fullscreen and borderless fullscreen detection uses window bounds and the Windows shell state. It may miss a transition or suppress an effect in a regular window.

CursorFlow does not rewrite your cursor scheme in the registry. It supports readable color frames up to 256 pixels per side. It verifies a backup of each animated cursor (.ani) before use. Unsupported animations are skipped and playback may restart.

Diagnostics and recovery

To collect a log, enable Log to File and open %LOCALAPPDATA%\Flow\Flow.log in File Explorer. Include the time, application, cursor theme, display scaling and observed behavior in your report. Turn logging off after testing.

To test recovery, open the Details tab in Task Manager and show the Command line column. End only the CursorFlow.exe process without --guard. Leave the process tree and the guard running. If both processes stop, run CursorFlow.exe again. If needed, open main.cpl, select the Pointers tab and reapply your scheme.

Building and testing

Close CursorFlow and run build.cmd to compile Flow.cs with closedhand.xcur using the system .NET Framework 4.x compiler. The development build is named Flow.exe. Rename it to CursorFlow.exe for distribution. Run Flow.exe --check with CursorFlow closed to write check.txt in the working folder without changing system cursors.

The optional FlowStand.exe test window is built with build-stand.cmd. Drag the white header to move the window, click or hold the button, move across the cursor zones and drag the block. Press R to reset the counter and block position.
