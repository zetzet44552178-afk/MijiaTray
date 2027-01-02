# Mijia Tray 2.0.7 · Connection and integrations

Run MijiaTray.exe on the paired Windows PC. The tray uses .NET Framework 4.8. The optional Bridge requires the x64 ASP.NET Core Runtime 11. Neither the web server nor Telegram starts automatically.

## After a power outage

The lamp may respond to discovery before it accepts commands. Version 2.0.7 checks Yeelight LAN again after a miIO timeout. If Windows has both the old and new addresses cached, the app can try both and verifies the lamp’s ID before switching.

1. Check power and the home network. Press **Caps + D** once if you want to switch the light. To check the connection without toggling power, open **Settings → Diagnostics**.
2. Select **Check miIO backup** and check the saved token. Discovery on UDP 54321 alone does not verify control. The tested firmware 20 lamp did not respond to authenticated reads with the saved token. Leave a working Yeelight LAN connection in place.
3. If you have a current miIO token for this lamp, enter it in the local verification dialog. Never enter your Wi-Fi password there. If both protocols fail, you may need to set up the lamp again.

Use **RouterSetup.exe** for initial setup. Use **RestoreLamp.exe** only after physically resetting a previously paired lamp. A reset erases Wi-Fi settings and may remove pairings. Run the wizard alongside your original pairing files under the same Windows account. It checks the device identity and Yeelight LAN before sending the 2.4 GHz network settings. The setup access point is open. Use a trusted network with a unique password.

## Stopping unwanted light effects

Under **Settings → Connection**, **Stop light effects (Yeelight LAN)** is enabled by default for the primary lamp. It confirms an active effect twice, stops it, and checks the result. If the light was previously off, the app tries to restore that state. It leaves steady lights alone. Disable this option if you use effects from other apps.

The guard requires an awake PC and a LAN connection. It remembers the last confirmed power state in `flow-state.txt`. A new pairing invalidates that record. The guard cannot correct electrical flicker. The connection log uses UTC.

## Browser remote and QR code

1. Keep the PC on and connect the phone to the same trusted private network. Use router mode.
2. Run Phone.cmd, confirm the prompt and open the QR image at the path printed in the console. Scan it on your phone. The session link also works directly.
3. Keep the console open. Press Ctrl+C to stop the server. Scan the new code after each restart.

Anyone with the private link and network access can control the light. HTTP on port 18731 is unencrypted by default. Never forward the port to the internet. Firewall policy or Wi-Fi client isolation may block the connection.

For HTTPS set MIJIA_PFX to your certificate file path, MIJIA_DNS to its local hostname and MIJIA_PFX_PASSWORD to the key password in the process environment. The phone must trust the certificate. On HTTPS, use the browser's install or add-to-home-screen option where available. Control requires a live connection.

## Command line

Run from the installation directory as the same Windows user as Mijia Tray.

```powershell
.\Bridge\MijiaBridge.exe status
.\Bridge\MijiaBridge.exe on
.\Bridge\MijiaBridge.exe bright 50
.\Bridge\MijiaBridge.exe ct 4000
.\Bridge\MijiaBridge.exe profile 2
.\Bridge\MijiaBridge.exe sleep 30
```

Other commands include off, toggle, boost, undo and sleep 0. If queued is true, check status again for confirmation.

## Telegram

Use a dedicated bot without a webhook or another polling client. Set MIJIA_CHAT_ID to your own positive numeric private chat ID. Supply MIJIA_BOT_TOKEN privately in the process environment. Keep the token out of messages, screenshots, command history and source control. Run `Bridge\MijiaBridge.exe telegram` and send /start in your private chat. Only that sender and chat are accepted. Telegram receives your commands and the bot's replies.

For the optional keyboard Mini App, host only mini.html, lamp.css, lamp.js, lamp.svg and app.webmanifest from Bridge/wwwroot on a separate HTTPS site. Set MIJIA_MINI_URL to the complete mini.html URL before starting the bot. Launch from the bot keyboard. The Mini App sends a single command and closes. Use the private web remote for continuous control.

## Home Assistant

See [home-assistant.yaml](Bridge/home-assistant.yaml). Set the PC LAN address and keep the Bearer token in secrets.yaml. Update the session key after restarting the web remote. Call rest_command.mijia_tray with a command such as bright 50. This example does not create a light entity.

## Compatibility and updates

Under Devices enter up to eight comma-separated Yeelight LAN IPv4 addresses on the same private Ethernet /24. Use stable addresses. Extra devices need power, bright and ct support from 2700 to 6500 K. Choose a lamp or group to turn it on or off or copy the primary lamp state once. Bridge commands target the primary lamp.

The update checker uses GitHub releases. It compares the asset SHA-256 with GitHub metadata and asks before replacing MijiaTray.exe. If startup or the status check fails, it attempts to restore the prior executable. Update the Bridge and router wizard from the full ZIP. Back up your paired installation before replacing files.

The app cannot pair the first-generation MJGJD01YL dial directly. Support for that remote requires a compatible external serial event source. Recovery after a power outage depends on firmware and LAN availability.
