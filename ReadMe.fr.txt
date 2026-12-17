HS-BitLockerContainer 1.2.0
===========================
HubeSoft – Licence MIT – https://hubesoft.de

Créer, ouvrir et fermer des conteneurs chiffrés BitLocker sur n’importe
quel lecteur.

Un conteneur est un fichier unique (.vhdx) sur un SSD, une clé USB ou un
lecteur réseau. Seul le contenu de ce fichier est chiffré, pas le lecteur
entier. Une fois ouvert, le conteneur apparaît comme un lecteur à part
entière dans l’Explorateur.

Configuration requise
---------------------
- Windows 10 ou 11 (64 bits).
- Droits d’administrateur : l’attachement des conteneurs et BitLocker
  les exigent. Windows demande une confirmation à chaque démarrage.
- Pour CRÉER des conteneurs chiffrés : Windows Professionnel, Entreprise
  ou Éducation. Windows Famille ne peut pas créer de conteneurs
  BitLocker ; le programme affiche alors un avertissement.

Installation
------------
Avec le programme d’installation (recommandé) :
  Lancez HS-BitLockerContainer_Setup.exe et suivez l’assistant.
  L’installation se fait pour tous les utilisateurs dans « Programmes »
  (avec droits d’administrateur, car le programme lui-même s’exécute
  avec ces droits). Désinstallation via Paramètres Windows > Applications.

Remarque sur Windows SmartScreen :
  Le programme et le programme d’installation ne sont pas signés
  numériquement. Au premier démarrage, Windows peut donc afficher
  « Windows a protégé votre ordinateur » ou « Éditeur inconnu ».
  Démarrez via « Informations complémentaires » > « Exécuter quand même ».

Sans installation (portable) :
  Décompressez le fichier ZIP et double-cliquez sur
  HS-BitLockerContainer.exe. Placez de préférence le dossier à un
  endroit où seuls les administrateurs peuvent écrire.

Utilisation
-----------
1. « Nouveau conteneur … » : choisissez l’emplacement et la taille,
   ainsi que le type (dynamique ou taille fixe), le système de fichiers
   (NTFS ou exFAT) et le chiffrement (par défaut XTS-AES 256 bits).
2. Code d’accès : le faire générer (recommandé) ou le choisir vous-même
   (de 8 à 256 caractères).
3. Après la création, le programme affiche le code d’accès et la clé de
   récupération à 48 chiffres. Copiez-les, enregistrez-les dans un
   fichier texte ou imprimez-les et conservez-les en lieu sûr – PAS
   dans le conteneur lui-même. Sans code ni clé, les données sont
   perdues.
4. Le nouveau conteneur est ensuite ouvert comme lecteur. « Fermer » le
   verrouille et le détache.
5. « Ouvrir » attache un conteneur de la liste et demande le code
   d’accès ou la clé de récupération.
6. « Ajouter un conteneur existant … » ajoute un fichier .vhdx à la
   liste ; vous pouvez aussi le faire glisser sur la fenêtre.
7. Lettre de lecteur : elle peut être choisie à la création (par défaut
   « automatique »). Le programme la mémorise pour chaque conteneur,
   l’affiche dans la colonne « Lecteur » et la réutilise à l’ouverture.
   Si elle est occupée, il propose la lettre libre suivante. Conteneur
   fermé, « Lettre de lecteur … » la modifie ou la remet sur
   « automatique ».

Carte à puce (YubiKey)
----------------------
À la place du code d’accès ou en plus de celui-ci, un conteneur peut
être protégé par une carte à puce et son code PIN, p. ex. une YubiKey
avec la fonction PIV. Cela utilise la protection par certificat de
BitLocker lui-même ; l’Explorateur peut alors aussi déverrouiller le
conteneur dès que la carte est insérée.

Configuration (YubiKey, une fois) avec YubiKey Manager (ykman) :
  ykman piv keys generate --algorithm RSA2048 9a pub.pem
  ykman piv certificates generate --subject "CN=HS-BitLockerContainer" --valid-days 3650 9a pub.pem
Attention : cela occupe l’emplacement 9A et écrase ce qui s’y trouve.
Débranchez ensuite brièvement la YubiKey et rebranchez-la.

Utilisation :
- Nouveau conteneur > Protection : " carte à puce ou code d’accès " ou "
  carte à puce uniquement ".
- Conteneur ouvert : Outils > Modifier la protection … définit,
  remplace ou supprime le code d’accès et la carte à puce.

Bon à savoir :
- Un conteneur n’est pas plus sûr que son accès le plus faible. Tant
  qu’un code d’accès existe, la carte à puce protège surtout contre les
  codes observés ou enregistrés, pas contre les attaques sur le fichier.
  Seule l’option " carte à puce uniquement " offre une vraie protection
  à deux facteurs.
- La clé de récupération ouvre toujours le conteneur ; sans la carte,
  c’est le seul accès.
- Par défaut, Windows n’autorise pas les certificats auto-signés pour
  BitLocker. Le programme définit donc sur le PC la stratégie
  SelfSignedCertificates sous HKLM\SOFTWARE\Policies\Microsoft\FVE. Il
  n’a pas encore été vérifié si d’autres PC en ont aussi besoin pour
  déverrouiller.
- Après plusieurs codes PIN erronés, la carte se bloque ; elle se
  débloque avec le PUK (ykman piv access unblock-pin).
- Renouveler le certificat : le programme prévient 30 jours avant
  l’expiration. Créez un nouveau certificat dans un emplacement libre
  (p. ex. 9D), ouvrez le conteneur, puis Outils > Modifier la
  protection, carte à puce " remplacer ". Ce n’est qu’ensuite
  qu’il faut écraser l’ancien certificat sur la carte. Il n’a pas été
  vérifié si un certificat expiré déverrouille encore.

Lecteurs réseau
---------------
Les conteneurs sur des lecteurs réseau sont possibles. Certains stockages
réseau (p. ex. le NAS d’une FRITZ!Box) ne prennent en charge que les
conteneurs de taille fixe. Tant que le conteneur est ouvert, la connexion
réseau doit rester disponible.

Journal
-------
Chaque opération (création, ouverture, fermeture) est consignée dans
  %LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle
Le journal ne contient ni le code d’accès ni la clé de récupération,
seulement l’ID de la clé. Le menu « Outils » ouvre le dernier journal et
le dossier. Les 200 derniers journaux sont conservés.

Remarques
---------
- Menu « Langue » : « Comme Windows » (par défaut) suit la langue
  d’affichage de Windows (allemand, anglais, espagnol ou français, sinon
  anglais). Le paramètre de démarrage /lang:de, /lang:en, /lang:es ou
  /lang:fr ne vaut que pour ce démarrage.
- Menu « Apparence » : « Système » (par défaut) suit le mode
  d’application clair/sombre de Windows ; sinon toujours « Clair » ou
  « Sombre ». Le choix et la liste des conteneurs sont enregistrés dans
  %APPDATA%\HubeSoft\HS-BitLockerContainer\einstellungen.ini
- À la fermeture, le programme demande s’il faut fermer les conteneurs
  ouverts.
- Utilisation au clavier : Alt affiche les touches d’accès ; Tab passe
  d’un champ à l’autre.
- Accessibilité : la police suit le réglage « Taille du texte » de
  Windows (au moins 10 pt), tous les textes respectent le contraste
  minimal WCAG 2.1 AA, les messages d’état sont annoncés aux lecteurs
  d’écran. Un thème de contraste Windows est appliqué automatiquement.

Licence
-------
HS-BitLockerContainer est gratuit : Licence MIT, Copyright (c) 2026
HubeSoft (voir LICENSE.txt).

Site web : https://hubesoft.de

Versions
--------
1.2.0  Protection par carte à puce (p. ex. YubiKey avec code PIN) :
       à la création, « carte à puce ou code d’accès » ou « carte à
       puce uniquement » ; pour les conteneurs ouverts via Outils >
       Modifier la protection (changer ou retirer code et carte) ;
       avertissement avant l’expiration du certificat, renouvellement
       en une étape.
1.1.0  Lettre de lecteur au choix pour chaque conteneur, mémorisée et
       affichée dans la liste ; si elle est occupée, le programme
       propose la suivante libre. Lors de la création d’un conteneur,
       Windows n’affiche plus le
       message « Vous devez formater le disque ». À l’ouverture, le
       champ de saisie du déverrouillage a immédiatement le focus.
1.0.0  Première version stable, testée sous Windows 11 Professionnel.
       Après le déverrouillage, l’Explorateur affiche désormais le
       lecteur du conteneur ; les fenêtres de l’Explorateur ouvertes
       sur le conteneur n’empêchent plus sa fermeture.
0.9.0  Première préversion en allemand, anglais, espagnol et français.
