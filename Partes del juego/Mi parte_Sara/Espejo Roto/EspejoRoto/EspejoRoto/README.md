# Espejo Roto — proyecto Unity

Conversión de `Espejo_Roto___v3__1_.html` a un proyecto de Unity (novela visual, 3 capítulos, 2 finales).

## Cómo abrirlo
1. Unity Hub → **Add → Add project from disk** → elige esta carpeta (`EspejoRoto`).
2. Abre con Unity **2022.3 LTS** o más nuevo (si tienes otra versión, Hub te ofrecerá abrirlo con ella; acepta la actualización).
3. La primera vez se crea sola la escena `Assets/Scenes/Main.unity`. Si no aparece: menú **Espejo Roto → Crear escena Main y configurar Build**.
4. Pulsa **Play**. No hay que arrastrar nada: `Game.cs` se crea sola al iniciar y construye toda la interfaz por código.

## Qué hay dentro
- `Assets/Scripts/Game.cs` — lógica completa (diálogos, elecciones, banderas, guardado, historial, perfiles, finales).
- `Assets/Scripts/Kit.cs` — utilidades para construir la UI (uGUI) por código.
- `Assets/Scripts/StoryData.cs` — clases de datos de la historia y del guardado.
- `Assets/Resources/Story/story.json` — los 168 nodos de la historia (mismo grafo que el HTML). Editable.
- `Assets/Resources/Backgrounds` — 8 fondos (el sendero de tarde/noche venía en una sola imagen y se separó en `tarde.png` y `noche.png`).
- `Assets/Resources/Sprites` — Douglas, Alina y el detective (sombra y revelado).
- `Assets/Resources/Portraits` — retratos del cuadro de diálogo.
- `Assets/Editor` — importación de imágenes sin reescalar y la creación de la escena.

## Cosas a tener en cuenta
- **Fondo «Investigación» (`inv.png`)**: en el HTML original ese SVG apunta a un PNG de tu PC (`Sala de investigación con tablero de pistas.png`) que no estaba incrustado, por eso se ve roto. Reemplaza `Assets/Resources/Backgrounds/inv.png` por esa imagen (1920×1080) y listo.
- **Fuente**: el HTML usaba *Special Elite* (Google Fonts). En Unity se usa la fuente integrada. Para usar la original, copia `SpecialElite.ttf` a `Assets/Resources/Fonts/`.
- **Guardado**: usa `PlayerPrefs` (equivale al `localStorage` del HTML).
- **Controles**: clic / Espacio / Enter avanzan el texto; Esc abre o cierra el menú de pausa.
- **Entrada**: el proyecto usa el Input Manager clásico. Si Unity 6 te muestra errores de entrada: *Edit → Project Settings → Player → Active Input Handling → Both* (o Input Manager (Old)).
- Sigue sin haber audio (igual que en el HTML).
