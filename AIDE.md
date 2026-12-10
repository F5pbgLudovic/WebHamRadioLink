# WebHamRadioLink 1.05 — aide (français) — @F5PBG 2026

Programme **Windows** qui télécommande **[HamRadioLink](https://github.com/F5pbgLudovic/HamRadioLink)** (1.93 ou plus pour toutes les fonctions ci-dessous, 1.36 pour la liaison TLS, à télécharger sur https://github.com/F5pbgLudovic/HamRadioLink/releases/latest) depuis un autre PC, par le réseau local ou **par Internet** : face avant du poste, son de réception, émission.

![Face avant](docs/face-avant.png)

## 1. Côté PC du poste (HamRadioLink)
1. Bouton **Serveur** > case **Télécommande Android** (c'est le même serveur que pour l'application Android).
2. **Mot de passe** (6 caractères au moins ; en prendre un long pour Internet) et **identifiant** (facultatif).
3. **Accès par Internet chiffré (TLS)** : cocher, port 7822 par défaut. **TLS seulement** : ne pas ouvrir le port en clair (recommandé dès que le PC est joignable depuis Internet ).
4. La fenêtre affiche l'**empreinte SHA-256 du certificat** (créé automatiquement une fois) : la noter.
5. Gardez la fenêtre HamRadioLink **ouverte (non réduite)** : le client voit le poste qu'elle affiche.
6. Son de réception : clic droit sur le volume (AF) > carte son du poste. Émission : clic droit sur PTT > carte son d'émission de ce poste.

## 2. Accès par Internet (box et pare-feu)
- Sur votre box, **rediriger le port TCP TLS** (7822) vers l'adresse du PC du poste ; ne **jamais** rediriger le port en clair (7820).
- Une adresse qui change : utiliser un nom d'hôte dynamique (service DynDNS de votre box ou d'un fournisseur).
- Windows peut demander d'autoriser HamRadioLink dans le pare-feu.
- Alternative encore plus sûre : ne rien ouvrir et passer par un **VPN** que vous installez vous-même, puis se connecter à l'adresse locale.

## 3. Côté PC distant (WebHamRadioLink)
1. Télécharger `WebHamRadioLink.exe` dans les *Releases* du dépôt, le lancer (Windows peut afficher un avertissement SmartScreen : le programme n'est pas signé, « Informations complémentaires » puis « Exécuter quand même »).
2. **Réglages > Connexion** : adresse (ou nom Internet), port (TLS : 7822), identifiant, mot de passe, case **Liaison chiffrée (TLS)**, **Langue / Language** (23 langues, appliquée au prochain démarrage ; au premier lancement : langue de Windows si gérée, sinon anglais). Enregistrer.
   Bouton **Réseau LAN (local) / WAN (internet)** : un clic change d'adresse, de port et de TLS, mémorisés pour chaque réseau.
   Option : **Gain micro (%)** (100 = inchangé, à baisser si le son émis est saturé ; au relâchement du PTT la barre d'état donne la crête du micro).
   Option : Bouton **Tester la connexion** : vérifie l'adresse, le port, le TLS, la réponse de HamRadioLink et le mot de passe, et indique la cause en cas d'échec (port fermé sur la box, mauvais port, case TLS, mot de passe).
   Option : Bouton **Rechercher HamRadioLink** : trouve automatiquement le serveur (ports 7800-7899 de l'adresse saisie, 7820-7829 sur le réseau local) et reporte adresse, port et TLS.
   Option : Si la liaison est perdue en réseau LAN, l'appli cherche seule HamRadioLink sur le réseau local (diffusion UDP, ou ports 7820-7829) et met les réglages à jour s'il n'y en a qu'un.
3. **Première connexion chiffrée** : le programme affiche l'**empreinte** du certificat ; la **comparer à celle de HamRadioLink**, puis répondre Oui. Elle est mémorisée ; si elle change plus tard, la connexion est refusée (bouton « Oublier le certificat mémorisé » si le changement est normal).

## 4. Utilisation
- **Souris** : clic gauche = clic ; glisser = potentiomètres et curseurs ; **clic droit** = clic droit (verrou d'un organe, menus) ; **molette** = molette (fréquence…). Les menus qui s'ouvriraient sur le PC du poste s'affichent chez vous.
- **Barre du haut** : choix du **poste** ouvert dans HamRadioLink, **Son** actif/coupé, **Verrouiller** (plus aucune action possible jusqu'au prochain clic), **Réglages**, état de la liaison, **PTT**.
- **Émettre** : maintenir le bouton PTT **ou la touche Espace** (micro Windows par défaut). Le PTT est **relâché** si l'appui n'est pas renouvelé (1,2 s), si la liaison tombe, si la fenêtre perd le focus ou si le programme se ferme.
- **Fenêtres de HamRadioLink** (HamRadioLink **1.93** ou plus) : toutes les fenêtres du programme (ampli, moniteur CAT, menus, égaliseur, **journal (log)** et fiche de contact, réglages, affichage, boîtes de message, fenêtres Ouvrir / Enregistrer sous) s'affichent chez vous, **une fenêtre flottante chacune**, avec souris (clic, clic droit, molette) et **clavier** (texte, Entrée, Tab, Maj+Tab, Retour arrière, Suppr, flèches, Début/Fin, Page haut/bas, Échap). Bouton **Fenêtres** : ouvre l'**Ampli**, le **Moniteur CAT** ou le **Journal (log)** sur le PC du poste. Cliquer d'abord dans le champ voulu pour lui donner le focus. Fermer la fenêtre chez vous la ferme sur le PC du poste (sauf le journal). **Le journal et toutes ses données restent sur le PC du poste** : rien n'est stocké sur le PC distant. Attention : Suppr / Entrée dans la liste des contacts agissent comme devant le PC (suppression, ouverture) ; une boîte de message laissée ouverte bloque le poste tant qu'on n'y répond pas.
- **Vidéo** (bouton « Vidéo : auto / pleine / réduite », mémorisé) : **auto** = le serveur adapte résolution et qualité au débit mesuré (jusqu'à la taille réelle de la face) ; **pleine** = taille réelle, qualité 85 ; **réduite** = 800 px, qualité 50. Sans réglage, un ancien serveur envoie 1500 px de large au maximum.
- **Mise à jour** : Réglages > **Mise à jour** : version installée, case automatique (au démarrage, au plus toutes les 6 h : la nouvelle version est téléchargée puis le programme redémarre), **Rechercher**, **Télécharger et installer**. L'ancien exe est gardé en `.old`.

## 5. Sécurité et responsabilité
Liaison **chiffrée TLS 1.2** + **empreinte vérifiée** + identifiant/mot de passe par défi HMAC-SHA256 (le mot de passe ne circule pas) ; 5 mots de passe faux = adresse **bloquée 10 minutes** ; le mot de passe mémorisé est protégé par Windows. Selon la version de HamRadioLink, certaines touches dangereuses (éteindre le poste, Mesure ROS) peuvent rester refusées à distance. Vous restez responsable de l'émission à distance selon la réglementation de votre pays (opérateur licencié, surveillance, coupure).

## Voir aussi
Application Android [PhoneHamRadioLink](https://github.com/F5pbgLudovic/PhoneHamRadioLink) : même serveur HamRadioLink et même liaison chiffrée (identifiant et TLS pris en charge depuis sa version 1.01).

## Limites
Essais : poste virtuel (TLS, clic, PTT, micro, mise à jour). **Non essayé** : vrai poste à travers Internet, écoute de plusieurs heures ; l'émission reste à valider (commencer sur une charge). L'image est une capture de la fenêtre de HamRadioLink. Fenêtres, journal, clavier et vidéo adaptative : essayés seulement sur poste virtuel (moniteur CAT) ; **non essayés** : journal réel, sélecteurs de fichiers et boîtes de message (les sélecteurs de fichiers de Windows peuvent ne pas réagir à tous les clics), liaison lente. Un seul poste est visible à la fois (celui affiché), au plus 3 clients.
- **Diagnostic du son** : la barre de titre de la fenêtre affiche chaque seconde « son : reçu N paquets, niveau X %, jetés, erreurs ». Pas de son ? Si les paquets n'augmentent pas, le son n'arrive pas (carte son du poste non choisie dans HamRadioLink) ; si « erreurs » monte ou « SORTIE AUDIO NON OUVERTE » s'affiche, c'est la sortie audio de Windows de ce PC.
