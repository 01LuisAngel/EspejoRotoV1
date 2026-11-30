# Espejo Roto — Versión 2 (proyecto de Unity)

Novela visual de misterio: asumes el rol del **inspector** que guía los hilos desde las sombras.
Personajes: **Carlton Douglas** (siempre en pantalla), **Alina Lecr** (aparece en cuanto se la menciona) y el **Inspector** (el jugador, que elige los diálogos).

## Cómo abrirlo con Unity Hub
1. Descomprime `EspejoRoto-Unity.zip`.
2. Unity Hub → **Add → Add project from disk** → selecciona la carpeta `EspejoRoto-Unity`.
3. Abre con **Unity 2022.3 LTS** (si tienes otra versión, Unity ofrecerá actualizar el proyecto; acepta).
4. La primera vez se crea sola la escena `Assets/Scenes/Main.unity`. Si no, menú **Espejo Roto → Crear escena principal**.
5. Presiona **Play**.

## Estructura
| Ruta | Contenido |
|---|---|
| `Assets/Resources/Story/story.json` | Guion completo: 3 capítulos, opciones, pistas y finales |
| `Assets/Resources/Backgrounds/` | Escenarios: menu, pueblo, cabana, cafe, sala, sdia, snoche, cuarto, hospital, carretera |
| `Assets/Resources/Characters/` | Sprites y retratos de Douglas, Alina e Inspector, y la firma del forense |
| `Assets/Scripts/EspejoGame.cs` | Motor del juego e interfaz (se construye por código) |
| `Assets/Scripts/StoryData.cs` | Clases que leen el JSON |
| `Assets/Editor/EspejoRotoSetup.cs` | Crea la escena principal automáticamente |

## Menús
Inicio, Historial, Sonido y Menú (arriba a la derecha durante el juego), además de Pistas. Al tocar un personaje se abre su ficha.
El sonido (ambiente y tic-tac) se genera por código; para usar tus propios audios agrégalos en `Assets/Audio`.

## Notas
- La imagen de la **carretera** fue dibujada con la paleta nocturna de los demás escenarios (el PDF no traía esa imagen). Reemplázala conservando el nombre `carretera.jpg`.
- El **hospital** usa el boceto en gris del PDF.
- Para editar la historia modifica `story.json`: cada escena tiene `bg`, `chapter`, `clue`, `mood`, `noI`, `tic`, `lines` (`who`: N narrador, D Douglas, A Alina, X «XX», T inspector, F documento `título::cuerpo`), y `next` o `choices`. Una escena con `end` termina el juego.

## Equipo y aportaciones
| Integrante | Aportación |
|---|---|
| | |
