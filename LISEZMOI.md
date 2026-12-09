# WebHamRadioLink — LISEZMOI (démarrage rapide)

Programme **Windows** qui télécommande **[HamRadioLink](https://github.com/F5pbgLudovic/HamRadioLink)** (1.36 ou plus) par réseau local ou **par Internet** : face avant du poste, son de réception, émission (PTT + micro du PC), toutes les fenêtres (ampli, journal, dialogues) et vidéo adaptative au débit (HamRadioLink 1.93 ou plus).

1. **PC du poste** : HamRadioLink > bouton **Serveur** > **Télécommande Android** : cocher, mot de passe (6 caractères au moins), identifiant (facultatif), cocher **Accès par Internet chiffré (TLS)**. Noter l'**empreinte du certificat** affichée.
2. **Box** (accès par Internet) : rediriger le port TCP TLS (7822 par défaut) vers le PC du poste.
3. **PC distant** : télécharger `WebHamRadioLink.exe` (dernière *release*), le lancer, **Réglages > Connexion** : adresse (ou nom Internet), port TLS, identifiant, mot de passe, cocher **Liaison chiffrée (TLS)**. À la première connexion, **comparer l'empreinte** puis accepter.
4. Son : clic droit sur le volume AF dans HamRadioLink (carte son du poste) ; émission : clic droit sur PTT (carte son d'émission).

Mode d'emploi complet : [AIDE.md](AIDE.md) (français) · [HELP.md](HELP.md) (English) · [README.md](README.md).
73 de F5PBG.
