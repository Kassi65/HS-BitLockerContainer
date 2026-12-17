HS-BitLockerContainer 1.2.0
===========================
HubeSoft – Licencia MIT – https://hubesoft.de

Crear, abrir y cerrar contenedores cifrados con BitLocker en cualquier
unidad.

Un contenedor es un único archivo (.vhdx) en un SSD, una memoria USB o
una unidad de red. Solo se cifra el contenido de este archivo, no la
unidad completa. Una vez abierto, el contenedor aparece como una unidad
propia en el Explorador.

Requisitos
----------
- Windows 10 u 11 (64 bits).
- Derechos de administrador: conectar contenedores y BitLocker los
  requieren. Windows pide confirmación en cada inicio.
- Para CREAR contenedores cifrados: Windows Pro, Enterprise o Education.
  Windows Home no puede crear contenedores BitLocker; en ese caso el
  programa muestra un aviso.

Instalación
-----------
Con el instalador (recomendado):
  Ejecute HS-BitLockerContainer_Setup.exe y siga el asistente.
  Se instala para todos los usuarios en "Archivos de programa" (con
  derechos de administrador, porque el propio programa se ejecuta con
  ellos). Desinstalar en Configuración de Windows > Aplicaciones.

Nota sobre Windows SmartScreen:
  El programa y el instalador no están firmados digitalmente. Por eso,
  al iniciarlo por primera vez, Windows puede mostrar "Windows protegió
  su PC" o "Editor desconocido". Inicie con "Más información" >
  "Ejecutar de todas formas".

Sin instalación (portátil):
  Descomprima el archivo ZIP y haga doble clic en
  HS-BitLockerContainer.exe. Es preferible colocar la carpeta en un
  lugar donde solo los administradores puedan escribir.

Uso
---
1. "Nuevo contenedor …": elija ubicación y tamaño, además del tipo
   (dinámico o tamaño fijo), el sistema de archivos (NTFS o exFAT) y el
   cifrado (por defecto XTS-AES de 256 bits).
2. Código de acceso: dejar que se genere (recomendado) o elegirlo usted
   mismo (de 8 a 256 caracteres).
3. Tras crearlo, el programa muestra el código de acceso y la clave de
   recuperación de 48 dígitos. Cópielos, guárdelos como archivo de
   texto o imprímalos y consérvelos en un lugar seguro – NO dentro del
   propio contenedor. Sin código ni clave, los datos se pierden.
4. A continuación, el nuevo contenedor queda abierto como unidad.
   "Cerrar" lo bloquea y lo desconecta.
5. "Abrir" conecta un contenedor de la lista y pide el código de acceso
   o la clave de recuperación.
6. "Añadir existente …" agrega un archivo .vhdx a la lista; también se
   puede arrastrar a la ventana.
7. Letra de unidad: se puede elegir al crear (por defecto
   "automática"). El programa la recuerda para cada contenedor, la
   muestra en la columna "Unidad" y la vuelve a usar al abrir. Si está
   en uso, propone la siguiente letra libre. Con el contenedor cerrado,
   "Letra de unidad …" la cambia o la vuelve a poner en "automática".

Tarjeta inteligente (YubiKey)
-----------------------------
En lugar del código de acceso o además de él, un contenedor puede
protegerse con una tarjeta inteligente y su PIN, p. ej., un YubiKey con
función PIV. Se utiliza la protección por certificado del propio
BitLocker; así, el Explorador también puede desbloquear el contenedor en
cuanto se inserta la tarjeta.

Configuración (YubiKey, una vez) con YubiKey Manager (ykman):
  ykman piv keys generate --algorithm RSA2048 9a pub.pem
  ykman piv certificates generate --subject "CN=HS-BitLockerContainer" --valid-days 3650 9a pub.pem
Atención: se ocupa la ranura 9A y se sobrescribe lo que contenga.
Después, desconecte brevemente el YubiKey y vuelva a conectarlo.

Uso:
- Nuevo contenedor > Protección: "tarjeta inteligente o código de
  acceso" o "solo tarjeta inteligente".
- Contenedor abierto: Herramientas > Cambiar protección … establece,
  sustituye o elimina el código de acceso y la tarjeta inteligente.

Conviene saber:
- Un contenedor solo es tan seguro como su acceso más débil. Mientras
  exista un código de acceso, la tarjeta inteligente protege sobre todo
  frente a códigos observados o grabados, no frente a ataques al
  archivo. La verdadera protección de dos factores la ofrece "solo
  tarjeta inteligente".
- La clave de recuperación siempre abre el contenedor; sin la tarjeta es
  el único acceso.
- De forma predeterminada, Windows no permite certificados autofirmados
  para BitLocker. Por eso el programa establece en el equipo la
  directiva SelfSignedCertificates en
  HKLM\SOFTWARE\Policies\Microsoft\FVE. Aún no se ha comprobado si otros
  equipos también la necesitan para desbloquear.
- Tras varios PIN incorrectos la tarjeta se bloquea; se puede
  desbloquear con el PUK (ykman piv access unblock-pin).
- Renovar el certificado: el programa avisa 30 días antes de que
  caduque. Cree un certificado nuevo en una ranura libre (p. ej., 9D),
  abra el contenedor y use Herramientas > Cambiar protección, tarjeta
  inteligente "sustituir". Solo después sobrescriba el
  certificado antiguo en la tarjeta. No se ha comprobado si un
  certificado caducado sigue desbloqueando.

Unidades de red
---------------
Es posible usar contenedores en unidades de red. Algunos almacenamientos
de red (p. ej. el NAS de una FRITZ!Box) solo admiten contenedores de
tamaño fijo. Mientras el contenedor esté abierto, la conexión de red debe
mantenerse.

Registro
--------
Cada operación (crear, abrir, cerrar) se registra en
  %LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle
El registro no contiene ni el código de acceso ni la clave de
recuperación, solo el ID de la clave. El menú "Herramientas" abre el
último registro y la carpeta. Se conservan los últimos 200 registros.

Notas
-----
- Menú "Idioma": "Como Windows" (por defecto) sigue el idioma de
  visualización de Windows (alemán, inglés, español o francés; si no,
  inglés). El parámetro de inicio /lang:de, /lang:en, /lang:es o
  /lang:fr solo se aplica a ese inicio.
- Menú "Apariencia": "Sistema" (por defecto) sigue el modo de aplicación
  claro/oscuro de Windows; alternativamente siempre "Claro" u "Oscuro".
  La selección y la lista de contenedores se guardan en
  %APPDATA%\HubeSoft\HS-BitLockerContainer\einstellungen.ini
- Al salir, el programa pregunta si se deben cerrar los contenedores
  abiertos.
- Uso con teclado: Alt muestra las teclas de acceso; Tab cambia de
  campo.
- Accesibilidad: la fuente sigue el ajuste "Tamaño del texto" de Windows
  (al menos 10 pt), todos los textos cumplen el contraste mínimo de
  WCAG 2.1 AA y los mensajes de estado se anuncian a los lectores de
  pantalla. Un tema de contraste de Windows se aplica automáticamente.

Licencia
--------
HS-BitLockerContainer es gratuito: Licencia MIT, Copyright (c) 2026
HubeSoft (ver LICENSE.txt).

Sitio web: https://hubesoft.de

Versiones
---------
1.2.0  Protección con tarjeta inteligente (p. ej., YubiKey con PIN):
       al crear, "tarjeta inteligente o código de acceso" o "solo
       tarjeta inteligente"; para contenedores abiertos en Herramientas >
       Cambiar protección (cambiar o eliminar código y tarjeta);
       aviso antes de que caduque el certificado, renovación en un paso.
1.1.0  Letra de unidad seleccionable por contenedor, recordada y
       mostrada en la lista; si está en uso, el programa propone la
       siguiente libre. Al crear un contenedor ya no aparece el
       mensaje de Windows "Debe formatear el disco". Al abrir, el
       campo de entrada del diálogo de desbloqueo tiene el foco de
       inmediato.
1.0.0  Primera versión estable, probada en Windows 11 Pro. Tras el
       desbloqueo, el Explorador muestra ahora la unidad del
       contenedor; las ventanas del Explorador abiertas en el
       contenedor ya no impiden cerrarlo.
0.9.0  Primera versión preliminar en alemán, inglés, español y francés.
