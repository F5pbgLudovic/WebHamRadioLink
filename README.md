# WebHamRadioLink — par F5PBG, 2026

*[English version below](#english)*

**WebHamRadioLink** est un programme **Windows** (un seul exe de 55 Ko, rien à installer) qui télécommande **[HamRadioLink](https://github.com/F5pbgLudovic/HamRadioLink)** (version 1.36 ou plus) depuis un autre PC, par le **réseau local** ou **par Internet** : il affiche la **face avant du poste**, rejoue votre souris sur les vrais boutons, apporte le **son de réception** et permet d'**émettre** (PTT + micro du PC).

![Face avant](docs/face-avant.png)

## Fonctions
- **Face avant fidèle** : clic, glisser (potentiomètres), clic droit (verrou, menus), molette (fréquence…) ; les menus du PC du poste s'affichent chez vous.
- **Toutes les fenêtres de HamRadioLink** (ampli, moniteur CAT, **journal (log)**, réglages, boîtes de message, Ouvrir / Enregistrer sous) en fenêtres flottantes, souris + **clavier** ; le journal reste sur le PC du poste (HamRadioLink 1.93 ou plus).
- **Interface en 23 langues** (choix dans Réglages > Connexion)
- **Réseau LAN / WAN** (un bouton, adresse, port et TLS mémorisés pour chacun), **Tester la connexion**, **Rechercher HamRadioLink**, recherche automatique en cas de perte de liaison (LAN)
- **Gain micro** et limiteur doux
- **Vidéo pleine résolution adaptative** au débit (auto / pleine / réduite).
- **Son de réception** et **émission** (bouton PTT maintenu ou touche Espace, micro Windows) ; PTT **relâché** si la liaison tombe, si l'appui n'est pas renouvelé (1,2 s), si la fenêtre perd le focus ; **verrou** de la fenêtre.
- **Internet sécurisé** : liaison **TLS 1.2**, certificat vérifié par son **empreinte SHA-256** (comparée à celle de HamRadioLink à la première connexion), **identifiant + mot de passe** par défi HMAC-SHA256 (le mot de passe ne circule jamais), 5 essais faux = adresse bloquée 10 minutes, mot de passe mémorisé protégé par Windows.
- **Mise à jour intégrée** (automatique ou manuelle) depuis les *releases* de ce dépôt.

![Émission](docs/emission.png)

## Installation
1. **PC du poste** : HamRadioLink 1.36 ou plus > bouton **Serveur** > **Télécommande Android** : mot de passe, identifiant (facultatif), **Accès par Internet chiffré (TLS)** (port 7822), noter l'**empreinte**. Pour Internet : rediriger ce port TCP de la box vers le PC (jamais le port en clair).
2. **PC distant** : télécharger `WebHamRadioLink.exe` dans les [Releases](../../releases/latest) (SmartScreen peut avertir : programme non signé), le lancer, **Réglages > Connexion** : adresse, port, identifiant, mot de passe, **Liaison chiffrée (TLS)** ; comparer l'empreinte à la première connexion.

![Réglages](docs/reglages.png)

Mode d'emploi détaillé : [AIDE.md](AIDE.md) (français) · [HELP.md](HELP.md) (English).

## Compilation
C# 5 / .NET Framework 4 (présent dans Windows), aucune bibliothèque tierce : `.\build.ps1` (compilateur `csc` de Windows, sortie `dist\WebHamRadioLink.exe`). Options : `--data=dossier` (réglages dans un autre dossier, pour les essais).

## Limites
Essais : poste virtuel (TLS, clic, PTT, micro, mise à jour). **Non essayé** : vrai poste à travers Internet ; l'émission reste à valider. Vous restez responsable de l'émission à distance selon la réglementation de votre pays.

**Voir aussi** : l'application Android [PhoneHamRadioLink](https://github.com/F5pbgLudovic/PhoneHamRadioLink) (même serveur HamRadioLink ; depuis sa version 1.01 elle gère aussi l'identifiant et le TLS).

Licence **GNU GPL v3** — voir [LICENSE](LICENSE) et [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). **73 de F5PBG.**

---

<a id="english"></a>
# WebHamRadioLink — by F5PBG, 2026

**WebHamRadioLink** is a **Windows** program (a single 55 KB exe, nothing to install) that remote-controls **[HamRadioLink](https://github.com/F5pbgLudovic/HamRadioLink)** (version 1.36 or later) from another PC, over the **local network** or **over the Internet**: it shows the **radio front panel**, replays your mouse on the real controls, brings the **receive audio** and lets you **transmit** (PTT + PC microphone).

## Features
- **Faithful front panel**: click, drag (knobs), right click (lock, menus), wheel (frequency…); the radio PC's menus appear on your screen.
- **All HamRadioLink windows** (amplifier, CAT monitor, **log book**, settings, message boxes, Open / Save as) as floating windows, mouse + **keyboard**; the log book stays on the radio PC (HamRadioLink 1.93 or later).
- **Interface in 23 languages** (Settings > Connection)
- **LAN / WAN network** button (address, port and TLS remembered for each), **Test connection**, **Search HamRadioLink**, automatic search when the link is lost (LAN)
- **Mic gain** and soft limiter
- **Full-resolution video adapting to the throughput** (auto / full / reduced).
- **Receive audio** and **transmit** (hold the PTT button or the Space bar, Windows microphone); PTT **released** if the link drops, if the press is not renewed (1.2 s), if the window loses focus; window **lock**.
- **Secure Internet**: **TLS 1.2** link, certificate checked by its **SHA-256 fingerprint** (compared with HamRadioLink's at first connection), **user name + password** by HMAC-SHA256 challenge (the password never travels), 5 wrong tries = address blocked for 10 minutes, stored password protected by Windows.
- **Built-in updates** (automatic or manual) from this repository's *releases*.

## Installation
1. **Radio PC**: HamRadioLink 1.36 or later > **Serveur** button > **Télécommande Android**: password, optional user name, **Accès par Internet chiffré (TLS)** (port 7822), write down the **fingerprint**. For the Internet: forward this TCP port on your router to the PC (never the plain port).
2. **Remote PC**: download `WebHamRadioLink.exe` from the [Releases](../../releases/latest) (SmartScreen may warn: unsigned program), run it, **Réglages > Connexion**: address, port, user name, password, **Liaison chiffrée (TLS)**; compare the fingerprint at first connection.

Detailed manual: [HELP.md](HELP.md) (English) · [AIDE.md](AIDE.md) (français).

## Building
C# 5 / .NET Framework 4 (included in Windows), no third-party library: `.\build.ps1` (Windows' own `csc` compiler, output `dist\WebHamRadioLink.exe`). Option: `--data=folder` (settings in another folder, for tests).

## Limits
Tried: virtual radio (TLS, click, PTT, microphone, update). **Not tried**: real radio across the Internet; transmit still has to be validated. You remain responsible for remote transmission under your country's regulations.

**See also**: the Android app [PhoneHamRadioLink](https://github.com/F5pbgLudovic/PhoneHamRadioLink) (same HamRadioLink server; since its version 1.01 it also handles the user name and TLS).

**GNU GPL v3** licence — see [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). **73 de F5PBG.**
