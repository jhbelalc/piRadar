# Bloqueo de piRadar con la seguridad del teléfono (1.8)

Aprobado por el usuario el 2026-12-07. Versión 1.8.0, build 32.

## Objetivo
Si alguien tiene el teléfono desbloqueado en la mano (se lo prestaron), no debe poder abrir piRadar y ver las cuentas.
piRadar pide la autenticación nativa del sistema: Face ID / Touch ID o el código en iOS; huella, rostro o PIN/patrón/
contraseña en Android. piRadar no guarda ninguna clave propia ni ve datos biométricos.

## Decisiones
- Opcional y **desactivado** por defecto. Aviso de una sola vez en Inicio ("Nuevo: protege piRadar…") con "Activar" y
  cerrar; solo si el teléfono tiene bloqueo configurado y la opción está apagada.
- Pide autenticación al abrir la app y al volver tras estar en segundo plano más del tiempo elegido:
  **Inmediatamente / 1 minuto (predeterminado) / 5 minutos**.
- Activar y desactivar exigen una autenticación correcta (así se confirma que funciona).
- Pantalla de bloqueo: logo de piRadar con el radar **girando**, nombre "piRadar", versión actual
  ("Versión 1.8.0 (32)"), "piRadar está bloqueado" y botón **Desbloquear**. Al aparecer lanza la ventana del sistema una
  vez; si se cancela, queda la pantalla con el botón. Cubre todo (también diálogos abiertos); la app sigue montada
  debajo para no perder un formulario a medias.
- No se bloquean las capturas de pantalla. Solo se oculta la miniatura en apps recientes: iOS con una vista nativa
  encima al pasar a inactiva; Android 13+ con `SetRecentsScreenshotEnabled(false)` mientras el bloqueo está activado
  (antes de 13 no se oculta: aceptado).
- Volver de la cámara, galería, selector de archivos, menú de compartir o de la propia ventana de autenticación **no**
  bloquea (esas pantallas mandan la app a segundo plano). Abrir el correo o el navegador sí cuenta como salir.
- Imagen o PDF compartido desde otra app con la app bloqueada: se procesa después de desbloquear.
- Si el bloqueo está activado pero el teléfono ya no tiene bloqueo configurado (o se restauró un respaldo con el bloqueo
  activado en un teléfono sin bloqueo): no se bloquea, se avisa una vez por arranque y Ajustes lo explica.
- No se ata la clave de la BD a la biometría: al cambiar huellas o rostro el sistema invalida esas claves y se
  perderían los datos.

## Diseño
- Core: `AppLockPolicy` (pura, con pruebas): decide si bloquear según activado, tiempo, momento en que pasó a segundo
  plano y ahora; opciones de tiempo válidas; lectura tolerante de la preferencia guardada.
- Data: claves `AppLock` ("1"/"0") y `AppLockTimeout` (segundos: 0, 60, 300) en `AppSetting`. Sin migración. El respaldo
  ya incluye `AppSetting`.
- App:
  - `IDeviceAuthenticator` con `GetAvailabilityAsync` (Available / NotConfigured / Unsupported) y `AuthenticateAsync`
    (Success / Cancelled / Failed / Unavailable). iOS: `LAContext` con `DeviceOwnerAuthentication`. Android:
    `AndroidX.Biometric.BiometricPrompt` con `BIOMETRIC_WEAK | DEVICE_CREDENTIAL` (válido desde API 24 vía AndroidX).
  - `AppLockState` (singleton): carga la preferencia al abrir la BD (antes de mostrar la app, sin parpadeo de datos),
    `IsLocked`, `Changed`, `UnlockAsync`, `KeepUnlocked()` (`IDisposable`) alrededor de selectores, compartir y la
    propia autenticación; escucha `Window.Stopped`/`Resumed`.
  - `LockScreen` encima de todo en `MainLayout`; ajuste en Ajustes; aviso en Inicio; `AppShell` espera al desbloqueo
    para abrir un documento entrante.
  - iOS: `NSFaceIDUsageDescription` en `Info.plist` y en `{es,en}.lproj/InfoPlist.strings`.
- Ayuda (es/en) en la sección de Ajustes; ficha de tienda y notas de versión después, con permiso.

## Pruebas
- Unitarias de `AppLockPolicy` y de la ayuda (las existentes).
- Simulador iOS: Face ID simulado (inscrito y coincidencia por `notifyutil`). Emulador Android: huella simulada
  (`adb -e emu finger touch 1`) y PIN.
- Teléfonos reales del usuario: iPhone (Face ID) y Honor (huella/rostro).

## Decisiones de la revisión (paso 3)
- `KeepUnlocked` no abre un hueco: la hora de segundo plano se guarda siempre y, si la app salió por un flujo propio
  (cámara, selector, menú de compartir), al volver se usa como mínimo 5 minutos (`AppLockPolicy.EffectiveTimeout`).
- En Android, compartir a otra app cuenta como salir: `Share` vuelve al instante, así que `KeepUnlocked` ahí no cubre nada
  (en iOS el menú de compartir es propio de la app y sí cuenta como flujo propio).
- `LoadAsync` bloquea siempre que esté activado y disponible (arranque en frío o Activity recreada con el proceso vivo);
  solo `SkipLockOnNextLoad()`, llamado justo antes de un `forceLoad` intencional (idioma, restauración), conserva el estado.
  Si falla solo la consulta de disponibilidad, bloquea igual.
- Accesibilidad: bloqueada, la app queda montada pero `inert`/`aria-hidden`/`visibility:hidden`; la clase `app-locked` de
  `<body>` oculta diálogos, menús y avisos de MudBlazor; `LockScreen` es `role="dialog"` modal.
- La ventana del sistema se lanza sola una vez por vuelta a primer plano (`ForegroundGeneration`). En Android no se llama a
  `Authenticate` si la Activity no está iniciada, está terminando o guardó su estado (no habría callback).
- Cubiertas nativas (iOS al pasar a inactiva; Android en `OnStop`) se quitan cuando la pantalla de bloqueo avisa que ya se
  dibujó (`LockScreenShown`), con tope de 2 s. Si el teléfono pierde su bloqueo con la app en segundo plano, al intentar
  desbloquear se quita el bloqueo y se avisa de nuevo.
- Un documento compartido no se procesa si la app está bloqueada ni si volver la bloquearía (`WouldLockOnReturn`).

