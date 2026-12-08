# 🏙️ Al Filo — Experiencias Extremas en RV

> Prototipo de juego de Realidad Virtual para Android (Google Cardboard) desarrollado en Unity.
> Asignatura: Interfaces Inteligentes / Realidad Virtual — Universidad de La Laguna, curso 2026-27.
> Grupo: **[nº de grupo]** · Integrantes: **[Nombre 1]**, **[Nombre 2]**, **[Nombre 3]**

![Demo](docs/demo.gif)

---

## 1. Concepto

Estás en lo alto de un rascacielos en construcción, a 300 m del suelo. Subes en un montacargas abierto, caminas **de verdad** (andando en el sitio) por una viga de acero recogiendo banderas, y al llegar al borde **gritas para saltar**. Se despliega tu traje de alas y planeas entre edificios dirigiendo con la cabeza hasta aterrizar en la diana de una azotea.

La experiencia busca provocar la sensación de vértigo (experiencia extrema) cuidando a la vez el confort del jugador.

**Fases:** Menú → Montacargas → Viga → Salto (micrófono) → Planeo → Aterrizaje / Caída.

## 2. Cuestiones importantes para el uso

- **Requisitos:** móvil Android 8.0+ con giroscopio, acelerómetro y micrófono; visor Cardboard (o compatible).
- **Instalación:** descargar `AlFilo.apk` de la sección *Releases*, permitir "orígenes desconocidos" e instalar.
- **Permisos:** al arrancar se pide acceso al **micrófono**; es necesario para saltar (hay alternativa por mirada).
- **Controles:**
  | Acción | Cómo |
  |---|---|
  | Seleccionar / pulsar botones | Mirar el objeto 1,5 s (el retículo se rellena) o pulsar el botón del visor |
  | Caminar por la viga | Andar en el sitio (acelerómetro). En el editor: tecla `W` |
  | Saltar | Gritar "¡YA!" (micrófono) o mirar el botón *Saltar* |
  | Planear | Girar la cabeza para virar, mirar abajo para acelerar |
- **Seguridad:** juega **sentado o de pie en un espacio despejado**. Si notas mareo, quítate el visor. El menú incluye la opción *Modo confort* (viñeta al moverse).
- **Versión de Unity:** **Unity 6.6 (6000.6.12f1)** con *Google Cardboard XR Plugin* `v1.36.0`. *Active Input Handling*: `Both`.

## 3. Hitos de programación logrados

| Hito | Contenido de la asignatura relacionado | Script(s) |
|---|---|---|
| Interacción por mirada con tiempo de permanencia (dwell) y retículo | Interacción en RV / Raycasting | `GazeInteractor.cs`, `GazeButton.cs`, `IGazeable.cs` |
| Arquitectura por eventos (delegados / `event Action`) | Eventos y delegados en C# / Unity | `GameManager.cs` y suscriptores |
| Máquina de estados del juego | Programación de juegos en Unity | `GameManager.cs` |
| Locomoción "andar en el sitio" con acelerómetro | Sensores del móvil (interfaces multimodales) | `StepDetector.cs` |
| Detección de volumen de voz para lanzar acción | Micrófono / audio (interfaces multimodales) | `MicrophoneLoudness.cs`, `JumpTrigger.cs` |
| Movimiento físico de planeo dirigido por la cabeza | Físicas y transformaciones | `WingsuitController.cs` |
| Triggers y colisiones | Físicas en Unity | `ZoneTrigger.cs`, `Collectible.cs` |
| Técnicas de confort (viñeta dinámica, fundidos) | Recomendaciones de diseño RV | `ComfortVignette.cs`, `ScreenFader.cs` |
| Audio espacial 3D (viento, ciudad, grúas) | Sonido en RV | `[AudioSource 3D en escena]` |
| `[Añadir otros: animaciones, partículas, UI World Space, etc.]` | | |

## 4. Aspectos destacables

- **Interacción multimodal real:** el cuerpo (andar), la voz (gritar) y la cabeza (dirigir) son los controles; no hace falta mando.
- **Vértigo "honesto":** la altura se percibe por escala, sonido del viento espacializado y vistas del suelo, sin recurrir a movimientos bruscos de cámara.
- **Confort por diseño:** viñeta proporcional a la velocidad, horizonte siempre visible, sin rotaciones artificiales de cámara, fundidos en las transiciones.
- **Accesibilidad:** toda acción por sensor tiene alternativa por mirada.
- **Código desacoplado:** los componentes se comunican por eventos del `GameManager`.
- `[Añadid lo vuestro: diseño del escenario, assets propios, etc.]`

## 5. Sensores incluidos

| Sensor | Uso en el juego | Implementación |
|---|---|---|
| **Giroscopio / IMU** (tracking de cabeza) | Mirar, seleccionar por mirada y dirigir el planeo | Cardboard XR Plugin + `GazeInteractor`, `WingsuitController` |
| **Acelerómetro** | Detectar pasos reales para avanzar por la viga | `Input.acceleration` en `StepDetector` (filtro paso bajo + detección de picos) |
| **Micrófono** | Gritar para saltar | `Microphone` API, RMS → dB con umbral y duración mínima en `MicrophoneLoudness` |
| `[Opcional: magnetómetro/brújula, vibración háptica, cámara...]` | | |

## 6. GIF de ejecución

![Ejecución del juego](docs/demo.gif)

*(Grabado con `[scrcpy / grabador de pantalla de Android]` y convertido a GIF con `ffmpeg`.)*

## 7. Acta de acuerdos del grupo

**Reunión inicial — [fecha]** · Asistentes: [todos]
- Elegimos la temática *Experiencias Extremas* → concepto "Al Filo" (altura + salto + planeo).
- Herramientas: GitHub (ramas por funcionalidad + Pull Requests), Unity `[versión]`, comunicación por `[WhatsApp/Discord]`.
- Normas: commits en español, revisión de PR por otro miembro antes de mezclar a `main`.

**Reparto de tareas**

| Tarea | Responsable | Modo |
|---|---|---|
| Diseño del escenario (rascacielos, ciudad, viga) | [Nombre] | Individual |
| Interacción por mirada y UI | [Nombre] | Individual |
| Sensores: acelerómetro y micrófono | [Nombre] | Individual |
| Planeo y físicas | [Nombre] | Individual |
| Confort (viñeta, fundidos) y audio | [Nombre] | Individual |
| Integración, pruebas en dispositivo y build de la apk | Todos | Grupo |
| README, GIF y presentación | Todos | Grupo |

**Seguimiento**
| Fecha | Acuerdos / avances |
|---|---|
| [fecha] | [...] |
| [fecha] | [...] |

## 8. Checklist de recomendaciones de diseño de aplicaciones de RV

> ⚠️ Revisar contra el documento de recomendaciones del aula virtual y ajustar los puntos para que coincidan exactamente con su lista.

| Recomendación | Estado | Cómo / por qué |
|---|---|---|
| Mantener una tasa de frames alta y estable (≥ 60 fps en móvil) | ✅ Se contempla | Low-poly, luces horneadas, sin sombras en tiempo real |
| No mover la cámara sin que lo haga el usuario / no tomar el control de la cabeza | ✅ Se contempla | La cámara solo la rota el tracking |
| Evitar aceleraciones y rotaciones artificiales | ✅ Se contempla | Velocidad suavizada; sin giro por joystick |
| Reducir el campo de visión durante el movimiento (viñeta) | ✅ Se contempla | `ComfortVignette.cs` |
| Usar fundidos en lugar de cortes bruscos | ✅ Se contempla | `ScreenFader.cs` |
| Mantener un horizonte / referencia estable visible | ✅ Se contempla | Skyline siempre visible; cabina en el montacargas |
| UI en el espacio del mundo (world space), a distancia cómoda (1–3 m) | ✅ Se contempla | Canvas World Space a ~2 m |
| Texto grande y legible, alto contraste | ✅ Se contempla | |
| Retículo / feedback visual de la mirada | ✅ Se contempla | Retículo radial con progreso |
| Feedback auditivo de las acciones | ✅ Se contempla | Sonidos al seleccionar / recoger |
| Audio espacial 3D | ✅ Se contempla | |
| Evitar objetos demasiado cerca de los ojos | ✅ Se contempla | Clipping plane y colocación de objetos |
| Escala realista del mundo y altura de cámara correcta | ✅ Se contempla | |
| Sesiones cortas / permitir pausar o salir | ✅ Se contempla | Partidas de ~3 min, menú siempre accesible |
| Advertencia de seguridad y salud al inicio | ✅ Se contempla | Pantalla inicial |
| Opciones de confort configurables | ✅ Se contempla | Modo confort on/off |
| Alternativas de interacción (accesibilidad) | ✅ Se contempla | Mirada como alternativa a voz/pasos |
| Evitar parpadeos y patrones de alta frecuencia | ✅ Se contempla | |
| Locomoción por teletransporte | ❌ No se contempla | Se usa walk-in-place para reforzar la inmersión; mitigado con viñeta |
| Seguimiento posicional (6DoF) y límites de espacio (guardian) | ➖ No aplica | Cardboard es 3DoF |
| Interacción con mandos / manos | ➖ No aplica | Cardboard sin mandos |

## 9. Abrir el proyecto (para el grupo)

1. Clonar: `git clone https://github.com/pgreyesdev/RV-Extreme-Experience.git`
2. Unity Hub → **Add → Add project from disk** → elegir la carpeta clonada. Versión: **Unity 6000.6.12f1** (Unity 6.6; con otra versión Unity pedirá actualizar o degradar el proyecto) con **Android Build Support**.
3. La primera vez tarda (descarga paquetes, entre ellos Cardboard XR Plugin `v1.36.0`; hace falta tener **git** instalado).
4. Abrir `Assets/Scenes/AlFilo.unity` y pulsar Play. En el editor: **W** = dar un paso, **Alt / clic derecho + ratón** = mirar, **clic izquierdo** = botón del visor.
5. Para compilar la APK: File → Build Settings → Android → *Switch Platform* → Build.

Ya vienen configurados: Player Settings de Android, Cardboard en XR Plug-in Management y plantillas Gradle. Si algo se desconfigura: menú **Al Filo → Configurar Android**. Para regenerar la escena desde cero: **Al Filo → Construir escena** (¡sobrescribe los cambios hechos a mano en la escena!).

## 10. Estructura del repositorio

```
Assets/
├── Scenes/       AlFilo.unity (escena principal)
├── Editor/       AlFiloSceneBuilder (menú "Al Filo": construir escena / configurar Android)
├── Art/, Audio/  materiales y recursos generados
└── Scripts/
    ├── Core/         GameManager, SceneFlow
    ├── Interaction/  GazeInteractor, GazeButton, IGazeable, HeadTracking
    ├── Sensors/      MicrophoneLoudness, StepDetector
    ├── Gameplay/     WingsuitController, JumpTrigger, Collectible, ZoneTrigger, ElevatorLift, PlayerBody
    └── Comfort/      ComfortVignette, ScreenFader
```

## 11. Créditos y recursos externos

- `[Assets usados con su licencia y enlace]`
- `[Sonidos: freesound.org ...]`
