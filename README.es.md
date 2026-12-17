[English](README.md) · [Deutsch](README.de.md) · **Español** · [Français](README.fr.md)

# HS-BitLockerContainer

Crear, abrir y cerrar contenedores cifrados con BitLocker en cualquier unidad – gratuito y de código abierto.

<p>
  <img src="docs/screenshot-es-hell.png" alt="HS-BitLockerContainer con apariencia clara" width="49%">
  <img src="docs/screenshot-es-dunkel.png" alt="HS-BitLockerContainer con apariencia oscura" width="49%">
</p>

Un contenedor es un único archivo `.vhdx` en un SSD, una memoria USB o una unidad de red. BitLocker solo cifra el contenido de este archivo, no la unidad completa. Una vez abierto, el contenedor aparece como una unidad propia en el Explorador.

## Funciones

- Crea un contenedor en pocos pasos: ubicación, tamaño, dinámico o fijo, NTFS o exFAT, cifrado XTS-AES 256/128 o AES-CBC 256/128
- Código de acceso generado (recomendado) o elegido por usted
- Muestra el código de acceso y la clave de recuperación BitLocker de 48 dígitos – copiar, guardar como archivo de texto o imprimir; avisa si la clave se guarda dentro del contenedor o en la misma unidad
- Abre contenedores con el código de acceso o la clave de recuperación, los cierra (bloquea y desconecta) con un clic
- Tarjeta inteligente o YubiKey con PIN opcional (protección de dos factores mediante BitLocker): «tarjeta inteligente o código de acceso» o «solo tarjeta inteligente»; aviso antes de que caduque el certificado, renovación en un paso
- Letra de unidad por contenedor, elegida por usted o automática; el programa la recuerda, la muestra en la lista y propone la siguiente libre si está en uso
- Contenedores en unidades locales, memorias USB y unidades de red (con aviso sobre las limitaciones de red)
- Registro de cada operación – sin secretos, solo con el ID de la clave
- Interfaz e instalador en alemán, inglés, español y francés
- Apariencia clara y oscura (sigue a Windows por defecto), temas de contraste de Windows
- Accesible: contraste mínimo WCAG 2.1 AA, la fuente sigue el tamaño de texto de Windows, totalmente manejable con teclado, mensajes de estado para lectores de pantalla
- Programa de 64 bits, no requiere instalar ningún entorno de ejecución

## Comparación con TrueCrypt y VeraCrypt

HS-BitLockerContainer es perfectamente comparable con TrueCrypt y VeraCrypt. (TrueCrypt no se desarrolla desde 2014; VeraCrypt es su sucesor.)

La idea básica es casi idéntica: se crea un archivo contenedor cifrado, se abre con una contraseña y después se utiliza como una unidad normal.

La diferencia principal está en la implementación técnica:

- TrueCrypt/VeraCrypt utilizan una tecnología de cifrado propia.
- HS-BitLockerContainer utiliza Microsoft BitLocker y discos duros virtuales de Windows en formato VHDX.

### Comparación de funciones

| Característica | HS-BitLockerContainer | VeraCrypt |
|---|---|---|
| Archivos contenedores cifrados | ✅ VHDX | ✅ Contenedores propios |
| Montaje como unidad | ✅ Sí | ✅ Sí |
| Protección con contraseña | ✅ Sí | ✅ Sí |
| Cifrado AES-256 | ✅ Sí | ✅ Sí |
| Cifrado automático al escribir | ✅ Mediante BitLocker | ✅ Sí |
| Contenedores de crecimiento dinámico | ✅ Sí | ✅ Solo en NTFS |
| Memorias USB | ✅ Sí | ✅ Sí |
| Unidades de red | ✅ Sí ¹ | ✅ Sí ² |
| Windows 10/11 | ✅ Sí | ✅ Versión 1809 o posterior, y 11 |
| Linux/macOS | ❌ No (programa solo para Windows) | ✅ Sí |
| Windows Home | ❌ No permite crear ³ | ✅ Sí |
| Contenedores ocultos | ❌ No | ✅ Sí |
| Tarjeta inteligente / YubiKey | ✅ Certificado PIV con PIN (mediante BitLocker) | ✅ Archivo de claves en el token (PKCS #11) |
| Controlador de cifrado propio | ❌ No | ✅ Sí |
| Clave de recuperación | ✅ Sí | ❌ No, copia de la cabecera del volumen |
| Código abierto | Programa sí (MIT), BitLocker no | ✅ Sí |
| Derechos de administrador | En cada inicio | Para instalar; después se puede abrir sin ellos |

¹ Algunos almacenamientos en red (p. ej., FRITZ!Box NAS) solo admiten contenedores de tamaño fijo. Un contenedor no debe abrirse en dos equipos a la vez.

² Un archivo contenedor compartido solo puede montarse en modo de solo lectura desde varios sistemas.

³ La apertura en Windows Home está prevista, pero no se ha probado.

Situación a diciembre de 2026, VeraCrypt 1.26.31. Fuentes: [documentación de VeraCrypt](https://veracrypt.io/en/Documentation.html), [documentación de BitLocker de Microsoft](https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/), código fuente de HS-BitLockerContainer.

### Un enfoque técnico interesante

HS-BitLockerContainer no implementa ningún algoritmo de cifrado propio. En su lugar, el programa combina:

- discos duros virtuales (VHDX)
- el sistema de archivos de Windows NTFS o exFAT
- Microsoft BitLocker
- una interfaz gráfica para la gestión

Del cifrado propiamente dicho se encarga Windows.

Así, la aplicación no tiene que implementar la criptografía. A cambio depende de BitLocker, cuyo código fuente no es público.

Sin embargo, esto no significa automáticamente que la aplicación sea segura. Los errores en la inicialización, la gestión de contraseñas o el cierre de un contenedor también pueden afectar a la seguridad.

### Comparación de la seguridad

En principio, ambas soluciones pueden ofrecer un cifrado robusto.

**Ventajas de HS-BitLockerContainer:**

- Utiliza el cifrado BitLocker incluido en Windows (XTS-AES o AES-CBC, 128 o 256 bits).
- No instala ningún controlador de cifrado adicional.
- Clave de recuperación de 48 dígitos por si se pierde el código de acceso.
- Tarjeta inteligente o YubiKey con PIN opcional como segundo factor, sin más software que Windows.
- Puede generar un código de acceso aleatorio (20 caracteres).

**Desventajas de HS-BitLockerContainer:**

- Para crear se necesita Windows Pro, Enterprise o Education; no funciona en Linux ni macOS.
- El cifrado en sí (BitLocker) no es de código abierto.
- Sin contenedores ocultos ni archivos de claves; el archivo se reconoce como disco duro virtual.
- Al principio solo se cifra el espacio ocupado: incluso con tamaño fijo se puede ver desde fuera qué zonas no se han escrito nunca.
- Los códigos elegidos por el usuario solo se comprueban por su longitud (mínimo 8 caracteres).
- Proyecto joven sin auditoría de seguridad independiente; el programa y el instalador no están firmados digitalmente.

**Ventajas de VeraCrypt:**

- Cifrado de código abierto.
- Varios algoritmos de cifrado y derivación de claves configurable (PBKDF2 o Argon2id).
- Archivos de claves y volúmenes ocultos.
- Funciona en Windows (también Home), Linux, macOS, FreeBSD y OpenBSD.
- Auditado de forma independiente (Quarkslab, 2016).

**Desventajas de VeraCrypt:**

- Necesita un controlador propio, cuya instalación exige derechos de administrador.
- No tiene una clave de recuperación como la de BitLocker.
- Según la documentación, los contenedores dinámicos son bastante más lentos y menos seguros.
- Más opciones y, por tanto, más aprendizaje.
- La auditoría citada tiene diez años y examinó una versión anterior.

Qué solución conviene más depende del uso: HS-BitLockerContainer para contenedores sencillos en Windows Pro; VeraCrypt si importan el uso multiplataforma, el cifrado de código abierto o los volúmenes ocultos.

## Requisitos

- Windows 10 u 11 (64 bits). El .NET Framework 4.8 necesario forma parte de Windows.
- **Derechos de administrador:** conectar discos virtuales y BitLocker los requieren; Windows pide confirmación en cada inicio.
- **Para crear contenedores cifrados se necesita Windows Pro, Enterprise o Education.** Windows Home no ofrece BitLocker para estas unidades; allí el programa muestra un aviso.

## Descarga e instalación

| Archivo | Descripción |
|---|---|
| `HS-BitLockerContainer_Setup.exe` | Instalador (recomendado). Instala para todos los usuarios en *Archivos de programa* (requiere derechos de administrador, porque el propio programa se ejecuta con ellos); desinstalar en *Configuración › Aplicaciones*. |
| `HS-BitLockerContainer.zip` | Versión portátil: descomprimir y ejecutar `HS-BitLockerContainer.exe`. Es preferible guardar la carpeta donde solo los administradores puedan escribir. |

> **Nota sobre SmartScreen:** El programa y el instalador no están firmados digitalmente. Windows puede mostrar «Windows protegió su PC» al iniciarlo por primera vez. Elija *Más información › Ejecutar de todas formas*.

## Tarjeta inteligente (YubiKey)

En lugar del código de acceso o además de él, un contenedor puede protegerse con una tarjeta inteligente y su PIN, p. ej., un YubiKey con función PIV. Se utiliza la protección por certificado del propio BitLocker; así, el Explorador también puede desbloquear el contenedor en cuanto se inserta la tarjeta.

Configuración (YubiKey, una vez) con YubiKey Manager (`ykman`):

```powershell
ykman piv keys generate --algorithm RSA2048 9a pub.pem
ykman piv certificates generate --subject "CN=HS-BitLockerContainer" --valid-days 3650 9a pub.pem
```

Atención: se ocupa la ranura 9A y se sobrescribe lo que contenga. Después, desconecte brevemente el YubiKey y vuelva a conectarlo.

Uso:

- Nuevo contenedor › Protección: «tarjeta inteligente o código de acceso» o «solo tarjeta inteligente».
- Contenedor abierto: Herramientas › Cambiar protección … establece, sustituye o elimina el código de acceso y la tarjeta inteligente.

Conviene saber:

- Un contenedor solo es tan seguro como su acceso más débil. Mientras exista un código de acceso, la tarjeta inteligente protege sobre todo frente a códigos observados o grabados, no frente a ataques al archivo. La verdadera protección de dos factores la ofrece «solo tarjeta inteligente».
- La clave de recuperación siempre abre el contenedor; sin la tarjeta es el único acceso.
- De forma predeterminada, Windows no permite certificados autofirmados para BitLocker. Por eso el programa establece en el equipo la directiva `SelfSignedCertificates` en `HKLM\SOFTWARE\Policies\Microsoft\FVE`. Aún no se ha comprobado si otros equipos también la necesitan para desbloquear.
- Tras varios PIN incorrectos la tarjeta se bloquea; se puede desbloquear con el PUK (`ykman piv access unblock-pin`).
- Renovar el certificado: el programa avisa 30 días antes de que caduque. Cree un certificado nuevo en una ranura libre (p. ej., 9D), abra el contenedor y use Herramientas › Cambiar protección, tarjeta inteligente «sustituir». Solo después sobrescriba el certificado antiguo en la tarjeta. No se ha comprobado si un certificado caducado sigue desbloqueando.

## Unidades de red

Los contenedores en unidades de red funcionan, pero algunos almacenamientos de red (p. ej. el NAS de una FRITZ!Box) solo admiten contenedores de **tamaño fijo**. La conexión de red debe mantenerse mientras el contenedor esté abierto.

## Registro

Cada operación se registra en `%LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle` (se conservan los últimos 200). Los registros nunca contienen el código de acceso ni la clave de recuperación.

## Compilarlo usted mismo

Necesario: un [.NET SDK](https://dotnet.microsoft.com/download) actual y, para el instalador, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`).

```powershell
.\build.ps1                       # Pruebas, programa, ZIP e instalador → dist\
dotnet build src\HSBitLockerContainer.Core
.\tools\Test-Integration.ps1      # Como administrador: crea, abre y cierra contenedores de prueba
```

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Kassi65](https://github.com/Kassi65)
- Approvers: [Kassi65](https://github.com/Kassi65)

Los archivos del programa y la instalación se compilan desde este repositorio con GitHub Actions ([release.yml](.github/workflows/release.yml)) y se firman a través de SignPath; cada firma se aprueba manualmente.

Privacidad: el programa no transmite ninguna información a otros sistemas de la red, salvo que lo solicite expresamente el usuario o la persona que lo instala o maneja. (Original: «This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.»)

## Licencia

HS-BitLockerContainer es gratuito y está bajo la [Licencia MIT](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de).
