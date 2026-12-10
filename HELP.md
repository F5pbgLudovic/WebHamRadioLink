# WebHamRadioLink 1.05 — help (English) — @F5PBG 2026

**Windows** program that remote-controls **[HamRadioLink](https://github.com/F5pbgLudovic/HamRadioLink)** (1.93 or later for all features below, 1.36 for the TLS link, download from https://github.com/F5pbgLudovic/HamRadioLink/releases/latest) from another PC, over the local network or **over the Internet**: radio front panel, receive audio, transmit.

![Front panel](docs/face-avant.png)

## 1. Radio PC side (HamRadioLink)
1. **Serveur** (Server) button > **Télécommande Android** (Android remote) box (same server as the Android app).
2. **Password** (6 characters minimum; use a long one for the Internet) and **identifiant** (user name, optional).
3. **Accès par Internet chiffré (TLS)** (encrypted Internet access): tick it, port 7822 by default. **TLS seulement** (TLS only): do not open the plain port (recommended as soon as the PC is reachable from the Internet).
4. The window shows the **SHA-256 fingerprint of the certificate** (created automatically once): write it down.
5. Keep the HamRadioLink window **open (not minimised)**: the client sees the radio it displays.
6. Receive audio: right-click the volume (AF) knob > the radio's sound card. Transmit: right-click PTT > transmit sound card of that radio.

## 2. Internet access (router and firewall)
- On your router, **forward the TLS TCP port** (7822) to the radio PC; **never** forward the plain port (7820).
- Changing address: use a dynamic DNS host name (your router's or a provider's service).
- Windows may ask to allow HamRadioLink through the firewall.
- Even safer: open nothing and use a **VPN** you set up yourself, then connect to the local address.

## 3. Remote PC side (WebHamRadioLink)
1. Download `WebHamRadioLink.exe` from the repository *Releases* and run it (Windows may show a SmartScreen warning: the program is not code-signed, « More info » then « Run anyway »).
2. **Settings > Connection** (labels shown in French below are translated in your language): address (or Internet name), port (TLS: 7822), user name, password, **encrypted link (TLS)** box, **Langue / Language** (23 languages, applied at next start; on first launch the Windows language if supported, otherwise English). Save.
   **LAN (local) / WAN (Internet) network** button: one click switches address, port and TLS, remembered for each network.
   Option : **Mic gain (%)** (100 = unchanged; lower it if the transmitted audio is distorted; after releasing PTT the status bar shows the mic peak level).
   Option : **Test connection** button: checks address, port, TLS, HamRadioLink answer and password, and tells the likely cause on failure (port closed on the router, wrong port, TLS box, password).
   Option : **Search HamRadioLink** button: finds the server automatically (ports 7800-7899 of the typed address, 7820-7829 on the local network) and fills in address, port and TLS.
   Option : If the link is lost on the LAN network, the app searches the local network for HamRadioLink by itself (UDP broadcast, or ports 7820-7829) and updates the settings if exactly one is found.
3. **First encrypted connection**: the program shows the certificate **fingerprint**; **compare it with HamRadioLink's**, then answer Yes. It is remembered; if it ever changes the connection is refused (use « Oublier le certificat mémorisé » if the change is expected).

## 4. Use
- **Mouse**: left click = click; drag = knobs and sliders; **right click** = right click (lock a control, menus); **wheel** = mouse wheel (frequency…). Menus that would open on the radio PC appear on your screen.
- **Top bar**: choose the **radio** open in HamRadioLink, **Son** (sound) on/off, **Verrouiller** (lock: nothing can be done until the next click), **Réglages** (settings), link status, **PTT**.
- **Transmit**: hold the PTT button **or the Space bar** (default Windows microphone). PTT is **released** if the press is not renewed (1.2 s), if the link drops, if the window loses focus or if the program closes.
- **HamRadioLink windows** (HamRadioLink **1.93** or later): every window of the program (amplifier, CAT monitor, menus, equalizer, **log book (journal)** and contact form, settings, display, message boxes, Open / Save as dialogs) appears on your screen, **one floating window each**, with mouse (click, right click, wheel) and **keyboard** (text, Enter, Tab, Shift+Tab, Backspace, Delete, arrows, Home/End, Page up/down, Esc). **Fenêtres** button: opens the **Ampli** (amplifier), the **Moniteur CAT** (CAT monitor) or the **Journal (log)** on the radio PC. Click in the wanted field first to give it focus. Closing a window here closes it on the radio PC (except the log book). **The log book and all its data stay on the radio PC**: nothing is stored on the remote PC. Warning: Delete / Enter in the contact list act as in front of the PC (deletion, opening); a message box left open blocks the radio PC until answered.
- **Video** (button "Vidéo : auto / pleine / réduite", remembered): **auto** = the server adapts resolution and quality to the measured throughput (up to the real size of the panel); **pleine** (full) = real size, quality 85; **réduite** (reduced) = 800 px, quality 50. With no setting, an old server sends at most 1500 px wide.
- **Updates**: Réglages > **Mise à jour**: installed version, automatic box (at start-up, at most every 6 h: the new version is downloaded then the program restarts), **Rechercher** (search), **Télécharger et installer** (download and install). The old exe is kept as `.old`.

## 5. Security and responsibility
**TLS 1.2** encryption + **verified fingerprint** + user name/password by HMAC-SHA256 challenge (the password never travels); 5 wrong passwords = address **blocked for 10 minutes**; the stored password is protected by Windows. Depending on the HamRadioLink version, some dangerous keys (power off, SWR measurement) may stay refused remotely. You remain responsible for remote transmission under your country's regulations (licensed operator, supervision, cut-off).

## See also
Android app [PhoneHamRadioLink](https://github.com/F5pbgLudovic/PhoneHamRadioLink): same HamRadioLink server and same encrypted link (user name and TLS supported since its version 1.01).

## Limits
Tried: virtual radio (TLS, click, PTT, microphone, update). **Not tried**: real radio across the Internet, hours of listening; transmit still has to be validated (start on a dummy load). The picture is a capture of the HamRadioLink window. Windows, log book, keyboard and adaptive video: tried only on a virtual radio (CAT monitor); **not tried**: real log book, file dialogs and message boxes (Windows file dialogs may not react to every click), slow link. Only one radio is visible at a time (the displayed one), at most 3 clients.
- **Sound diagnostic**: the window title shows every second "son : reçu N paquets, niveau X %, jetés, erreurs" (packets received, peak level, dropped, errors). No sound? If the packet count does not grow, no sound arrives (receive sound card not chosen in HamRadioLink); if "erreurs" grows or "SORTIE AUDIO NON OUVERTE" shows, the problem is this PC's Windows audio output.
