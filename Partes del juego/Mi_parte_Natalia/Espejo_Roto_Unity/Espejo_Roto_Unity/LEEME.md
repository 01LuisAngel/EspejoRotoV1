# Espejo Roto – proyecto Unity

Conversión del juego `Espejo_Roto_v4.html` (novela visual) a un proyecto de Unity.

## Cómo abrirlo
1. Unity Hub → **Add → Add project from disk** → elige esta carpeta (`Espejo_Roto_Unity`).
2. Versión recomendada: **2022.3 LTS** o superior (Unity 6 también sirve; acepta el aviso de actualizar el proyecto).
3. La primera vez se crea sola la escena `Assets/Scenes/Main.unity`. Si no, menú **Espejo Roto → Crear / reparar escena Main**.
4. Pulsa **Play**. (El juego también arranca en cualquier escena vacía gracias al `Bootstrap`.)

## Estructura
- `Assets/Resources/story.json` – guion completo exportado del HTML (168 nodos, 6 decisiones, 2 finales, banderas).
- `Assets/Resources/Art/Backgrounds` – 8 fondos (los SVG del HTML ya rasterizados a 1920×1080).
- `Assets/Resources/Art/Sprites` – Douglas, Alina, Detective (sombra / revelado).
- `Assets/Resources/Art/Portraits` – retratos del cuadro de diálogo (2 emociones).
- `Assets/Resources/Art/UI` – pantalla de título y panel de pausa.
- `Assets/Scripts/EspejoRotoGame.cs` – lógica + interfaz (se construye por código sobre un Canvas).
- `Assets/Scripts/Story.cs` – modelos de datos y guardado.
- `_Original/` – el HTML original, por referencia.

## Qué se portó
Menú de título, nombre del jugador, diálogos con máquina de escribir, retratos, sprites y tintes, decisiones con banderas
(`mentira`, `how`), documentos, HUD con reloj, 3 ranuras de guardado (PlayerPrefs), historial, perfiles, opciones
(brillo y color de texto), menú de pausa, créditos, salida y los dos finales con el revelado del detective.
Controles: clic / Espacio / Enter avanzan, Esc abre pausa o cierra pantallas, flechas + Enter en los menús.

## Cosas a tener en cuenta
- Fuentes: el HTML usaba *Cormorant Garamond* y *Special Elite* (Google Fonts). Aquí se usa la fuente por defecto de Unity;
  para usar las originales, descarga los .ttf y colócalos como `Assets/Resources/Fonts/Main.ttf`.
- Audio: el original no tenía audio (opción de volumen "pendiente"), así que tampoco aquí.
- Modifica el texto del juego editando `story.json` (no hace falta tocar código).
