# Historique des versions

## 1.11 — 2026-12-10

- **Recherche automatique quand la liaison est perdue** (plus de 15 s, réseau « LAN » seulement, au plus toutes les 2 min, pas après un refus de mot de passe) : découverte par diffusion UDP (« HRL? », port 7823 ; HamRadioLink 1.97 ou plus), sinon balayage TCP des ports 7820 à 7829 du réseau local. Un seul serveur trouvé : réglages LAN mis à jour et liaison relancée ; plusieurs : message « Plusieurs HamRadioLink trouvés ».
- Textes traduits dans les 23 langues.

## 1.10 — 2026-12-10

- **Bouton « Rechercher HamRadioLink »** (Réglages > Connexion) : recherche automatique d'un serveur HamRadioLink : ports 7800 à 7899 de l'adresse saisie, puis ports 7820 à 7829 de chaque PC du réseau local. Un port n'est retenu que si le serveur répond comme la télécommande ; l'appli indique « en clair » ou « TLS » et reporte adresse, port et TLS dans les Réglages au choix d'une ligne.
- Textes traduits dans les 23 langues.

## 1.09 — 2026-12-10

- **Bouton « Tester la connexion »** (Réglages > Connexion) : test pas à pas de ce qui est saisi, sans l'enregistrer : adresse du PC (résolution du nom, réseau local ou public), port (joignable, refusé, délai dépassé), liaison chiffrée TLS (empreinte du certificat, comparée à celle mémorisée), réponse de HamRadioLink, identifiant et mot de passe. Chaque échec donne la cause probable. Le test d'identification compte comme une tentative de connexion côté serveur.
- Textes traduits dans les 23 langues.

## 1.08 — 2026-12-10

- **Bouton Réseau WAN (internet) / Réseau LAN (local)** en haut de l'onglet Connexion : un clic bascule entre les deux réseaux ; l'adresse, le port et la case TLS de chacun restent en mémoire. Au premier lancement, les anciens réglages sont rangés dans WAN s'ils étaient en TLS, sinon dans LAN.

## 1.07 — 2026-12-10

- **Micro du PC** : nouveau réglage **Gain micro (%)** (Réglages > Connexion, 100 = inchangé) et **limiteur doux** sur le son envoyé (plus d'écrêtage dur). Au relâchement du PTT, la barre d'état indique la crête du micro avant gain et signale en rouge une saturation à l'entrée (baisser alors le volume du micro dans Windows).
- Les nouveaux textes sont traduits dans les 23 langues. Fenêtre des Réglages agrandie.

## 1.06 — 2026-12-09

- **Interface multilingue** comme HamRadioLink : 23 langues (français, anglais, allemand, espagnol, italien, néerlandais, portugais, polonais, tchèque, slovaque, slovène, croate, hongrois, roumain, bulgare, grec, suédois, danois, norvégien, finnois, estonien, letton, lituanien). Choix dans Réglages > Connexion > Langue, appliqué au prochain démarrage ; au premier lancement, langue de Windows si gérée, sinon anglais.

## 1.05 — 2026-12-09

- **Touche Échap** envoyée aux fenêtres distantes (fermer un dialogue, annuler).
- Avec HamRadioLink **1.93** ou plus, toutes les fenêtres du programme s'affichent et se commandent à distance (réglages, affichage, journal, boîtes de message, fenêtres Ouvrir / Enregistrer sous) ; chacune ouvre une fenêtre flottante sur le PC distant. Avec un serveur plus ancien, le comportement reste celui de la 1.04.
- Pas encore essayé sur de vrais dialogues de fichiers ; les sélecteurs de fichiers de Windows peuvent ne pas réagir à tous les clics.

## 1.04 — 2026-12-09

- **Télécommande du journal (log)** : menu « Fenêtres » > « Journal (log) » ouvre le journal sur le PC de HamRadioLink et l'affiche ; la fiche de contact s'affiche aussi quand elle est ouverte. Les frappes au clavier (texte, Entrée, Tab, Retour arrière, Suppr, flèches, Début/Fin, Page haut/bas) sont envoyées à la fenêtre active. Le journal reste sur le PC de HamRadioLink : rien n'est stocké sur le PC distant.
- Attention : Suppr ou Entrée dans la liste des contacts agissent comme devant le PC (suppression, ouverture d'un contact).
- Nécessite HamRadioLink **1.90** ou plus pour le journal ; avec un serveur plus ancien le reste fonctionne comme en 1.03.
- Pas encore essayé sur un vrai journal.

## 1.03 — 2026-12-09

- **Fenêtres annexes de HamRadioLink** : ampli (panneau et gestion), moniteur CAT, menu, égaliseur de micro s'affichent dans des fenêtres flottantes du PC distant et se commandent à la souris (clic, clic droit, molette). Bouton « Fenêtres » pour ouvrir l'ampli ou le moniteur CAT. Le journal s'affiche mais n'est jamais fermé à distance ; la zone de saisie du moniteur CAT reste refusée.
- **Vidéo en pleine résolution, adaptative** : bouton « Vidéo » = auto (le serveur adapte résolution et qualité au débit mesuré), pleine (taille réelle) ou réduite (800 px). Le réglage est mémorisé.
- Ces deux fonctions nécessitent HamRadioLink **1.89** ou plus ; avec un serveur plus ancien le programme fonctionne comme avant.
- Essais : serveur HamRadioLink 1.89 sur poste virtuel (copie isolée) ; pas encore essayé sur une vraie liaison lente.

## 1.02 — 2026-12-09

Correctif : le son de réception n'était pas joué sur le PC distant (indicateur de tampon audio écrasé à l'ouverture de la sortie).

## 1.01 — 2026-12-09

Diagnostic du son dans la barre de titre (paquets reçus, niveau, jetés, erreurs).

## 1.00 — 2026-11-30

Première version publiée (@F5PBG 2026).

- Programme Windows (un seul exe de 47 Ko, .NET Framework 4 déjà présent dans Windows) qui télécommande **HamRadioLink** par réseau local ou **par Internet** : face avant du poste affichée, souris rejouée sur les vrais organes (clic, glisser, clic droit, molette), menus affichés sur le PC distant, son de réception, émission (bouton PTT maintenu ou touche Espace + micro du PC).
- **Liaison chiffrée TLS 1.2** avec certificat auto-signé vérifié par son **empreinte SHA-256** (à la première connexion, comparée à celle de HamRadioLink), **identifiant + mot de passe** (défi-réponse HMAC-SHA256, le mot de passe ne circule jamais), mot de passe mémorisé protégé par Windows (DPAPI).
- Sécurités d'émission : PTT relâché si l'appui n'est pas renouvelé (1,2 s), si la liaison tombe, si la fenêtre perd le focus ou si le programme se ferme ; **verrou** de la fenêtre.
- **Mise à jour** : Réglages > onglet « Mise à jour » (automatique au démarrage, au plus toutes les 6 h, ou recherche manuelle) depuis les releases de ce dépôt.
- Nécessite HamRadioLink **1.36** (liaison TLS, identifiant) ; la liaison en clair du réseau local fonctionne dès la 1.34.
- Essais : poste virtuel FTdx10 sur une copie isolée de HamRadioLink (TLS, clic, PTT, micro, mise à jour) ; pas encore essayé sur un vrai poste ni à travers Internet.
