# Guía de entrega — prototipo RV

## A. Montar el proyecto en Unity
1. Unity Hub → nuevo proyecto **3D (URP o Built-in)**, versión 2022.3 LTS (o la que uséis en prácticas) con módulo **Android Build Support** (SDK/NDK + OpenJDK).
2. Package Manager → *Add package from git URL* → `https://github.com/googlevr/cardboard-xr-plugin.git#v1.35.0` (la última compatible con 2022.3; desde la v1.36 exige Unity 6). Importad el sample *Hello Cardboard* como referencia.
3. Project Settings → XR Plug-in Management → pestaña Android → marcar **Cardboard XR Plugin**.
4. Player (Android): Minimum API Level 26+, Scripting Backend **IL2CPP**, **ARM64**, Graphics API **OpenGLES3**, *Active Input Handling* = **Both**, orientación **Landscape Left**.
5. Copiad la carpeta `Assets/Scripts` de este paquete a vuestro proyecto.

## B. Montar la escena (resumen)
- **PlayerRig** (vacío, tag `Player`, `CapsuleCollider` + `Rigidbody` kinematic) → hijo **Main Camera** con `GazeInteractor` y un Canvas hijo (World Space, a ~1 m) con el retículo (Image radial) y la viñeta (Image + CanvasGroup).
- **GameManager** (vacío) con `GameManager`, `MicrophoneLoudness`, `JumpTrigger`.
- En el PlayerRig: `StepDetector`, `WingsuitController`, `ComfortVignette`, `ScreenFader`.
- Escenario: rascacielos, viga estrecha, `ZoneTrigger` en inicio de viga, fin de viga, debajo de la viga (Fall, grande) y diana de aterrizaje. `Collectible` en banderas/anillos.
- Menú inicial con `GazeButton` → `onActivate` = `GameManager.StartGame`. Montacargas: animación que al terminar llame a `ReachBeam` (o usad el trigger).

## C. Generar la APK
File → Build Settings → Android → *Switch Platform* → añadir la escena → **Build** → `AlFilo.apk`. Para probar directamente: activad depuración USB en el móvil y usad *Build And Run*.

## D. Paquete Unity (proyecto completo)
En la ventana Project, clic derecho sobre `Assets` → **Export Package…** → marcar todo (incluye dependencias) → `AlFilo_GrupoX.unitypackage`. Subirlo a la entrega de Moodle.

## E. Zip del repositorio (solo scripts + README)
Desde la raíz del repo:
```bash
zip -r AlFilo_GrupoX_scripts.zip README.md Assets/Scripts -i '*.cs' 'README.md'
```
(En Windows: seleccionar `README.md` y la carpeta `Assets/Scripts`, clic derecho → Comprimir, y borrar los `.meta` si se cuelan.)

## F. GIF animado
1. Grabar la pantalla del móvil con **scrcpy** (`scrcpy --record demo.mp4`) o el grabador de Android.
2. Convertir: `ffmpeg -i demo.mp4 -vf "fps=12,scale=640:-1:flags=lanczos" -loop 0 docs/demo.gif`
3. Guardarlo en `docs/demo.gif` del repo (que pese < 10 MB).

## G. .gitignore
Usad la plantilla oficial de Unity (`Library/`, `Temp/`, `Build/`, `*.apk` fuera del repo; la apk va en *Releases*).

## H. Exposición del prototipo (≤ 8 min)
1 min concepto · 4 min demo en vivo (proyectando el móvil con scrcpy) · 2 min hitos técnicos y sensores · 1 min checklist de diseño y conclusiones. Ensayad con cronómetro.
