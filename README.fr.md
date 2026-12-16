[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Français**

# HS-BitLockerContainer

Créer, ouvrir et fermer des conteneurs chiffrés BitLocker sur n’importe quel lecteur – gratuit et open source.

<p>
  <img src="docs/screenshot-fr-hell.png" alt="HS-BitLockerContainer en apparence claire" width="49%">
  <img src="docs/screenshot-fr-dunkel.png" alt="HS-BitLockerContainer en apparence sombre" width="49%">
</p>

Un conteneur est un fichier `.vhdx` unique sur un SSD, une clé USB ou un lecteur réseau. BitLocker ne chiffre que le contenu de ce fichier, pas le lecteur entier. Une fois ouvert, le conteneur apparaît comme un lecteur à part entière dans l’Explorateur.

> **Préversion 0.9.0 :** Testée jusqu’ici uniquement sous Windows 11 Famille, où le chiffrement BitLocker n’est pas disponible. La création, l’attachement, le formatage et la fermeture des conteneurs sont testés ; **le chiffrement et le déverrouillage avec BitLocker ne le sont pas encore.** La version 1.0.0 suivra après des tests sous Windows Professionnel. Veuillez sauvegarder en plus vos données importantes.

## Fonctionnalités

- Crée un conteneur en quelques étapes : emplacement, taille, dynamique ou fixe, NTFS ou exFAT, chiffrement XTS-AES 256/128 ou AES-CBC 256/128
- Code d’accès généré (recommandé) ou choisi par vous
- Affiche le code d’accès et la clé de récupération BitLocker à 48 chiffres – copier, enregistrer en fichier texte ou imprimer ; avertit si la clé doit être enregistrée dans le conteneur ou sur le même lecteur
- Ouvre les conteneurs avec le code d’accès ou la clé de récupération, les ferme (verrouille et détache) en un clic
- Conteneurs sur lecteurs locaux, clés USB et lecteurs réseau (avec un avertissement sur les limites du réseau)
- Journal de chaque opération – sans secrets, uniquement avec l’ID de la clé
- Interface et programme d’installation en allemand, anglais, espagnol et français
- Apparence claire et sombre (suit Windows par défaut), thèmes de contraste Windows
- Accessible : contraste minimal WCAG 2.1 AA, la police suit la taille du texte de Windows, entièrement utilisable au clavier, messages d’état pour les lecteurs d’écran
- Programme 64 bits, aucune installation d’environnement d’exécution nécessaire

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

## Licence

HS-BitLockerContainer est gratuit et distribué sous [licence MIT](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de).
