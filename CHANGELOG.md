# Historique des versions

## 1.00 — 2026-11-30

Première version publiée (@F5PBG 2026).

- Programme Windows (un seul exe de 47 Ko, .NET Framework 4 déjà présent dans Windows) qui télécommande **HamRadioLink** par réseau local ou **par Internet** : face avant du poste affichée, souris rejouée sur les vrais organes (clic, glisser, clic droit, molette), menus affichés sur le PC distant, son de réception, émission (bouton PTT maintenu ou touche Espace + micro du PC).
- **Liaison chiffrée TLS 1.2** avec certificat auto-signé vérifié par son **empreinte SHA-256** (à la première connexion, comparée à celle de HamRadioLink), **identifiant + mot de passe** (défi-réponse HMAC-SHA256, le mot de passe ne circule jamais), mot de passe mémorisé protégé par Windows (DPAPI).
- Sécurités d'émission : PTT relâché si l'appui n'est pas renouvelé (1,2 s), si la liaison tombe, si la fenêtre perd le focus ou si le programme se ferme ; **verrou** de la fenêtre.
- **Mise à jour** : Réglages > onglet « Mise à jour » (automatique au démarrage, au plus toutes les 6 h, ou recherche manuelle) depuis les releases de ce dépôt.
- Nécessite HamRadioLink **1.36** (liaison TLS, identifiant) ; la liaison en clair du réseau local fonctionne dès la 1.34.
- Essais : poste virtuel FTdx10 sur une copie isolée de HamRadioLink (TLS, clic, PTT, micro, mise à jour) ; pas encore essayé sur un vrai poste ni à travers Internet.
