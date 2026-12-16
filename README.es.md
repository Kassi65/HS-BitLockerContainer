[English](README.md) · [Deutsch](README.de.md) · **Español** · [Français](README.fr.md)

# HS-BitLockerContainer

Crear, abrir y cerrar contenedores cifrados con BitLocker en cualquier unidad – gratuito y de código abierto.

<p>
  <img src="docs/screenshot-es-hell.png" alt="HS-BitLockerContainer con apariencia clara" width="49%">
  <img src="docs/screenshot-es-dunkel.png" alt="HS-BitLockerContainer con apariencia oscura" width="49%">
</p>

Un contenedor es un único archivo `.vhdx` en un SSD, una memoria USB o una unidad de red. BitLocker solo cifra el contenido de este archivo, no la unidad completa. Una vez abierto, el contenedor aparece como una unidad propia en el Explorador.

> **Versión preliminar 0.9.0:** Hasta ahora solo se ha probado en Windows 11 Home, donde el cifrado BitLocker no está disponible. Crear, conectar, formatear y cerrar contenedores está probado; **cifrar y desbloquear con BitLocker aún no se ha probado.** La versión 1.0.0 llegará tras las pruebas en Windows Pro. Haga además una copia de seguridad de los datos importantes.

## Funciones

- Crea un contenedor en pocos pasos: ubicación, tamaño, dinámico o fijo, NTFS o exFAT, cifrado XTS-AES 256/128 o AES-CBC 256/128
- Código de acceso generado (recomendado) o elegido por usted
- Muestra el código de acceso y la clave de recuperación BitLocker de 48 dígitos – copiar, guardar como archivo de texto o imprimir; avisa si la clave se guarda dentro del contenedor o en la misma unidad
- Abre contenedores con el código de acceso o la clave de recuperación, los cierra (bloquea y desconecta) con un clic
- Contenedores en unidades locales, memorias USB y unidades de red (con aviso sobre las limitaciones de red)
- Registro de cada operación – sin secretos, solo con el ID de la clave
- Interfaz e instalador en alemán, inglés, español y francés
- Apariencia clara y oscura (sigue a Windows por defecto), temas de contraste de Windows
- Accesible: contraste mínimo WCAG 2.1 AA, la fuente sigue el tamaño de texto de Windows, totalmente manejable con teclado, mensajes de estado para lectores de pantalla
- Programa de 64 bits, no requiere instalar ningún entorno de ejecución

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

## Licencia

HS-BitLockerContainer es gratuito y está bajo la [Licencia MIT](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de).
