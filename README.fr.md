[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Français**

# HS-BitLockerContainer

Créer, ouvrir et fermer des conteneurs chiffrés BitLocker sur n’importe quel lecteur – gratuit et open source.

<p>
  <img src="docs/screenshot-fr-hell.png" alt="HS-BitLockerContainer en apparence claire" width="49%">
  <img src="docs/screenshot-fr-dunkel.png" alt="HS-BitLockerContainer en apparence sombre" width="49%">
</p>

Un conteneur est un fichier `.vhdx` unique sur un SSD, une clé USB ou un lecteur réseau. BitLocker ne chiffre que le contenu de ce fichier, pas le lecteur entier. Une fois ouvert, le conteneur apparaît comme un lecteur à part entière dans l’Explorateur.

## Fonctionnalités

- Crée un conteneur en quelques étapes : emplacement, taille, dynamique ou fixe, NTFS ou exFAT, chiffrement XTS-AES 256/128 ou AES-CBC 256/128
- Code d’accès généré (recommandé) ou choisi par vous
- Affiche le code d’accès et la clé de récupération BitLocker à 48 chiffres – copier, enregistrer en fichier texte ou imprimer ; avertit si la clé doit être enregistrée dans le conteneur ou sur le même lecteur
- Ouvre les conteneurs avec le code d’accès ou la clé de récupération, les ferme (verrouille et détache) en un clic
- Carte à puce ou YubiKey avec code PIN en option (protection à deux facteurs via BitLocker) : « carte à puce ou code d’accès » ou « carte à puce uniquement » ; avertissement avant l’expiration du certificat, renouvellement en une étape
- Lettre de lecteur par conteneur, choisie par vous ou automatique ; le programme la mémorise, l’affiche dans la liste et propose la suivante libre si elle est occupée
- Conteneurs sur lecteurs locaux, clés USB et lecteurs réseau (avec un avertissement sur les limites du réseau)
- Journal de chaque opération – sans secrets, uniquement avec l’ID de la clé
- Interface et programme d’installation en allemand, anglais, espagnol et français
- Apparence claire et sombre (suit Windows par défaut), thèmes de contraste Windows
- Accessible : contraste minimal WCAG 2.1 AA, la police suit la taille du texte de Windows, entièrement utilisable au clavier, messages d’état pour les lecteurs d’écran
- Programme 64 bits, aucune installation d’environnement d’exécution nécessaire

## Comparaison avec TrueCrypt et VeraCrypt

HS-BitLockerContainer est tout à fait comparable à TrueCrypt et VeraCrypt. (TrueCrypt n’est plus développé depuis 2014 ; VeraCrypt est son successeur.)

L’idée de base est pratiquement identique : vous créez un fichier conteneur chiffré, vous l’ouvrez avec un mot de passe, puis vous l’utilisez comme un lecteur ordinaire.

La différence essentielle réside dans la mise en œuvre technique :

- TrueCrypt/VeraCrypt utilisent leur propre technologie de chiffrement.
- HS-BitLockerContainer utilise Microsoft BitLocker et des disques durs virtuels Windows au format VHDX.

### Comparaison des fonctions

| Caractéristique | HS-BitLockerContainer | VeraCrypt |
|---|---|---|
| Fichiers conteneurs chiffrés | ✅ VHDX | ✅ Conteneurs propres |
| Montage comme lecteur | ✅ Oui | ✅ Oui |
| Protection par mot de passe | ✅ Oui | ✅ Oui |
| Chiffrement AES-256 | ✅ Oui | ✅ Oui |
| Chiffrement automatique à l’écriture | ✅ Par BitLocker | ✅ Oui |
| Conteneurs à croissance dynamique | ✅ Oui | ✅ Sur NTFS uniquement |
| Clés USB | ✅ Oui | ✅ Oui |
| Lecteurs réseau | ✅ Oui ¹ | ✅ Oui ² |
| Windows 10/11 | ✅ Oui | ✅ Version 1809 ou ultérieure, et 11 |
| Linux/macOS | ❌ Non (programme Windows uniquement) | ✅ Oui |
| Windows Home | ❌ Création impossible ³ | ✅ Oui |
| Conteneurs cachés | ❌ Non | ✅ Oui |
| Carte à puce / YubiKey | ✅ Certificat PIV avec code PIN (via BitLocker) | ✅ Fichier de clé sur le jeton (PKCS #11) |
| Pilote de chiffrement propre | ❌ Non | ✅ Oui |
| Clé de récupération | ✅ Oui | ❌ Non, sauvegarde de l’en-tête du volume |
| Open source | Programme oui (MIT), BitLocker non | ✅ Oui |
| Droits d’administrateur | À chaque démarrage | Pour l’installation ; ouverture possible sans ensuite |

¹ Certains stockages réseau (p. ex. FRITZ!Box NAS) ne prennent en charge que les conteneurs de taille fixe. Un conteneur ne doit pas être ouvert sur deux PC en même temps.

² Un fichier conteneur partagé ne peut être monté qu’en lecture seule par plusieurs systèmes.

³ L’ouverture sous Windows Home est prévue, mais n’a pas été testée.

Situation en décembre 2026, VeraCrypt 1.26.31. Sources : [documentation de VeraCrypt](https://veracrypt.io/en/Documentation.html), [documentation BitLocker de Microsoft](https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/), code source de HS-BitLockerContainer.

### Une approche technique intéressante

HS-BitLockerContainer n’implémente aucun algorithme de chiffrement propre. Le programme combine à la place :

- des disques durs virtuels (VHDX)
- le système de fichiers Windows NTFS ou exFAT
- Microsoft BitLocker
- une interface graphique pour la gestion

C’est Windows qui assure le chiffrement proprement dit.

L’application n’a donc pas à implémenter elle-même la cryptographie. En contrepartie, elle dépend de BitLocker, dont le code source n’est pas public.

Cela ne signifie toutefois pas automatiquement que l’application est sûre. Des erreurs lors de l’initialisation, de la gestion des mots de passe ou de la fermeture d’un conteneur peuvent aussi concerner la sécurité.

### La sécurité en comparaison

En principe, les deux solutions peuvent offrir un chiffrement robuste.

**Avantages de HS-BitLockerContainer :**

- Utilise le chiffrement BitLocker inclus dans Windows (XTS-AES ou AES-CBC, 128 ou 256 bits).
- Aucun pilote de chiffrement supplémentaire.
- Clé de récupération à 48 chiffres en cas de perte du code d’accès.
- Carte à puce ou YubiKey avec code PIN en option comme second facteur, sans autre logiciel que Windows.
- Peut générer un code d’accès aléatoire (20 caractères).

**Inconvénients de HS-BitLockerContainer :**

- La création nécessite Windows Pro, Enterprise ou Education ; pas de Linux ni de macOS.
- Le chiffrement lui-même (BitLocker) n’est pas open source.
- Ni conteneurs cachés ni fichiers de clés ; le fichier est reconnaissable comme disque dur virtuel.
- Au départ, seul l’espace utilisé est chiffré : même avec une taille fixe, on peut voir de l’extérieur quelles zones n’ont jamais été écrites.
- Pour les codes choisis par l’utilisateur, seule la longueur est vérifiée (8 caractères au minimum).
- Projet récent sans audit de sécurité indépendant ; le programme et le setup ne sont pas signés numériquement.

**Avantages de VeraCrypt :**

- Chiffrement open source.
- Plusieurs algorithmes de chiffrement et dérivation de clé réglable (PBKDF2 ou Argon2id).
- Fichiers de clés et volumes cachés.
- Fonctionne sous Windows (y compris Home), Linux, macOS, FreeBSD et OpenBSD.
- Audit indépendant (Quarkslab, 2016).

**Inconvénients de VeraCrypt :**

- Nécessite son propre pilote, dont l’installation exige les droits d’administrateur.
- Pas de clé de récupération comme avec BitLocker.
- Selon la documentation, les conteneurs dynamiques sont nettement plus lents et moins sûrs.
- Davantage de réglages, donc une prise en main plus longue.
- L’audit cité a dix ans et portait sur une version plus ancienne.

La meilleure solution dépend de l’usage : HS-BitLockerContainer pour des conteneurs simples sous Windows Pro ; VeraCrypt si l’indépendance de la plateforme, un chiffrement open source ou des volumes cachés comptent.

## Configuration requise

- Windows 10 ou 11 (64 bits). Le .NET Framework 4.8 nécessaire fait partie de Windows.
- **Droits d’administrateur :** l’attachement de disques virtuels et BitLocker les exigent ; Windows demande une confirmation à chaque démarrage.
- **La création de conteneurs chiffrés nécessite Windows Professionnel, Entreprise ou Éducation.** Windows Famille ne propose pas BitLocker pour ces lecteurs ; le programme y affiche un avertissement.

## Téléchargement et installation

| Fichier | Description |
|---|---|
| `HS-BitLockerContainer_Setup.exe` | Programme d’installation (recommandé). Installe pour tous les utilisateurs dans *Programmes* (droits d’administrateur requis, car le programme lui-même s’exécute avec ces droits) ; désinstallation via *Paramètres › Applications*. |
| `HS-BitLockerContainer.zip` | Version portable : décompresser et lancer `HS-BitLockerContainer.exe`. Placez de préférence le dossier là où seuls les administrateurs peuvent écrire. |

> **Remarque sur SmartScreen :** Le programme et l’installation ne sont pas signés numériquement. Au premier démarrage, Windows peut afficher « Windows a protégé votre ordinateur ». Choisissez *Informations complémentaires › Exécuter quand même*.

## Carte à puce (YubiKey)

À la place du code d’accès ou en plus de celui-ci, un conteneur peut être protégé par une carte à puce et son code PIN, p. ex. une YubiKey avec la fonction PIV. Cela utilise la protection par certificat de BitLocker lui-même ; l’Explorateur peut alors aussi déverrouiller le conteneur dès que la carte est insérée.

Configuration (YubiKey, une fois) avec YubiKey Manager (`ykman`) :

```powershell
ykman piv keys generate --algorithm RSA2048 9a pub.pem
ykman piv certificates generate --subject "CN=HS-BitLockerContainer" --valid-days 3650 9a pub.pem
```

Attention : cela occupe l’emplacement 9A et écrase ce qui s’y trouve. Débranchez ensuite brièvement la YubiKey et rebranchez-la.

Utilisation :

- Nouveau conteneur › Protection : « carte à puce ou code d’accès » ou « carte à puce uniquement ».
- Conteneur ouvert : Outils › Modifier la protection … définit, remplace ou supprime le code d’accès et la carte à puce.

Bon à savoir :

- Un conteneur n’est pas plus sûr que son accès le plus faible. Tant qu’un code d’accès existe, la carte à puce protège surtout contre les codes observés ou enregistrés, pas contre les attaques sur le fichier. Seule l’option « carte à puce uniquement » offre une vraie protection à deux facteurs.
- La clé de récupération ouvre toujours le conteneur ; sans la carte, c’est le seul accès.
- Par défaut, Windows n’autorise pas les certificats auto-signés pour BitLocker. Le programme définit donc sur le PC la stratégie `SelfSignedCertificates` sous `HKLM\SOFTWARE\Policies\Microsoft\FVE`. Il n’a pas encore été vérifié si d’autres PC en ont aussi besoin pour déverrouiller.
- Après plusieurs codes PIN erronés, la carte se bloque ; elle se débloque avec le PUK (`ykman piv access unblock-pin`).
- Renouveler le certificat : le programme prévient 30 jours avant l’expiration. Créez un nouveau certificat dans un emplacement libre (p. ex. 9D), ouvrez le conteneur, puis Outils › Modifier la protection, carte à puce « remplacer ». Ce n’est qu’ensuite qu’il faut écraser l’ancien certificat sur la carte. Il n’a pas été vérifié si un certificat expiré déverrouille encore.

## Lecteurs réseau

Les conteneurs sur lecteurs réseau fonctionnent, mais certains stockages réseau (p. ex. le NAS d’une FRITZ!Box) ne prennent en charge que les conteneurs de **taille fixe**. La connexion réseau doit rester disponible tant que le conteneur est ouvert.

## Journal

Chaque opération est consignée dans `%LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle` (les 200 derniers sont conservés). Les journaux ne contiennent jamais le code d’accès ni la clé de récupération.

## Compiler soi-même

Nécessaire : un [.NET SDK](https://dotnet.microsoft.com/download) récent et, pour l’installation, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`).

```powershell
.\build.ps1                       # Tests, programme, ZIP et installation → dist\
dotnet build src\HSBitLockerContainer.Core
.\tools\Test-Integration.ps1      # En tant qu’administrateur : crée, ouvre et ferme des conteneurs de test
```

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Kassi65](https://github.com/Kassi65)
- Approvers: [Kassi65](https://github.com/Kassi65)

Les fichiers du programme et l’installation sont compilés depuis ce dépôt par GitHub Actions ([release.yml](.github/workflows/release.yml)) et signés via SignPath ; chaque signature est approuvée manuellement.

Confidentialité : le programme ne transmet aucune information à d’autres systèmes du réseau, sauf demande expresse de l’utilisateur ou de la personne qui l’installe ou l’utilise. (Original : « This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. »)

## Licence

HS-BitLockerContainer est gratuit et distribué sous [licence MIT](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de).
