# Run VR Warehouse on Quest 2 and an HDMI screen

The game runs on the Windows laptop. USB carries PC VR to the Quest 2. HDMI duplicates the laptop display for the audience. **Start Link inside the headset before launching the game.** You can use the game's desktop window for the audience without looking for a separate Live View button.

## Prepare the laptop once

1. Check the laptop's exact GPU and Windows version against [Meta's PC requirements](https://www.meta.com/help/quest/140991407990979/). Plug the laptop into power and update its graphics driver.
2. Install [Meta Horizon Link for Windows](https://www.meta.com/quest/setup/), sign in and complete setup. Update and charge the Quest 2 and check both Touch controllers.
3. Download **VR-Warehouse-Windows.zip** from the [Windows prerelease](https://github.com/joethegrapedev/VR-content/releases/tag/windows-link-v1-rc3). Skip the source archives and Android APK. Right-click the ZIP and choose **Extract All** to a new folder under Documents. Allow 4 GB of free space. Never overwrite an earlier session folder.
4. Double-click **Check-Install.cmd**. It checks the game files and write access. Close Excel and any running copy of Warehouse first. This version uses the native Oculus runtime. No Unity editor, Developer Mode, ADB or OpenXR runtime change is needed.

## Start each session

1. Clear the play space, check the headset boundary, secure the wrist straps and keep the cable clear of feet. Have a helper manage the laptop.
2. Open Horizon Link on Windows. Turn on the Quest 2. Connect it directly to a USB 3.2 port with a USB-C data cable rated at least 5 Gbps. Follow any device setup prompts.
3. Use the wired Link option in Meta Horizon Link on the laptop. If the headset shows Link in Quick Settings, select the computer and launch with Air Link off. Wait until PC VR is visible inside the headset. [Meta wired setup](https://www.meta.com/help/quest/509273027107091/).
4. Double-click **Start-Warehouse.cmd** on Windows. Press Enter once Link is ready. The launcher starts RSAF_VRWarehouse.exe. Use a test name and select a 3-minute session. Confirm the wearer is inside the warehouse in 3D and can look around and interact. Seeing a flat desktop in the headset alone is insufficient.
5. Close private windows and silence notifications. Connect HDMI, select the corresponding input on the big screen, then press **Windows + P → Duplicate**. Bring the game window to the front and maximize it if available. Have the wearer turn their head while a helper checks that the audience sees one moving view. Check the intended audio output after connecting HDMI.

## Check the session

Choose 3 or 10 minutes, enter a name and select the correct PPE. Check that the wrist timer counts up before leaving the room. Pause stops the clock. End Session records DNF and returns to the menu after about three seconds. Start a second session to verify the reset.

## If something fails

- **No wired Link** — Check Settings → Link in the headset, try a different data cable or direct USB port and restart both devices. Resolve this before opening the game. See [Meta troubleshooting](https://www.meta.com/help/quest/975178886590868/).
- **Game runs only on the laptop** — Quit the game, confirm the wired PC VR environment is active, check the Link device status and relaunch. If Link explicitly blocks an outside-store app, verify the package's origin before allowing it in Link settings. Restore the prior setting afterward.
- **Laptop view works but HDMI is blank** — Check screen input, cable and [Windows projection mode](https://support.microsoft.com/en-us/windows/hardware/display-graphics/troubleshooting-blank-screens-in-windows). If the laptop view itself is black or split, HDMI will duplicate that problem. Double-click **Show-Mirror.cmd** to try the Oculus Mirror utility included with some Link installations. Maximize that window. It may also show system menus. For a custom install, use `Start-Warehouse.cmd -Mirror -LinkRoot "D:\Oculus"` from Command Prompt.
- **Still blocked** — Record the game version, GPU, Windows version, exact message and the first failed step. Note separately what appeared in the headset, laptop window and HDMI display.

## Rehearsal on the actual demo equipment

- [ ] Wired Link enters PC VR with Air Link off.
- [ ] The game starts in stereo and follows head movements without freezing.
- [ ] Both controllers track and a player can complete one warehouse activity.
- [ ] HDMI shows a single live view throughout the activity. Audio reaches the intended device.
- [ ] Quit the game, reconnect Link, relaunch and repeat with a second player.

After the session, quit the game, exit Link, disconnect the cable and return **Windows + P** to the original display mode.


## Results and troubleshooting

Keep the whole extracted folder writable. The game writes player details under `RSAF_VRWarehouse_Data/_MyProject/saves` and results under `RSAF_VRWarehouse_Data/Output`. Check for a new row after completing a run. The 3-minute file is RSAF_VIP_Leaderboard.xls and the 10-minute file is RSAF_Leaderboard.xls. Close the game before copying the files. Keep names and scores private. Back up results before upgrading.

If a launch fails, paste `%LOCALAPPDATA%\VR Warehouse\Logs` into File Explorer. Inspect the newest Player log and remove personal details before sharing. If scripts are blocked by local policy, ask your administrator. With Link already running, the underlying game is **RSAF_VRWarehouse.exe**. Keep the adjacent data folder and DLLs intact.
