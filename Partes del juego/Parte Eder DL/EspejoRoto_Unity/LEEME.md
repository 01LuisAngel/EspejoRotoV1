# Espejo Roto · proyecto de Unity

Migración de `Espejo_Roto_v6.html`. Unity 2022.3 LTS, pipeline Built-in, sin plugins de terceros.

## Cómo abrirlo (3 pasos)

Los PNG ya vienen generados en `Assets/Sprites/`. El paso 1 solo sirve para regenerarlos.

1. En una terminal, dentro de `EspejoRoto_Unity/`:

       pip install Pillow resvg-py
       python extract_assets.py "C:\ruta\a\Espejo_Roto_v6.html"

2. En Unity Hub: **Add > Add project from disk**, elige la carpeta `EspejoRoto_Unity` y ábrela con
   Unity 2022.3 LTS. Si Hub pide la versión 2022.3.50f1 y tienes otra 2022.3, selecciona la tuya.

3. Espera a que termine la importación: se crea y abre `Assets/Scenes/MainScene.unity`.
   Pulsa **Play** (vista Game en 16:9). Si la escena no aparece, usa el menú
   **Espejo Roto > Construir Escena**.

## Estructura

| Ruta | Contenido |
|---|---|
| `Assets/Scripts/StoryData.cs` | 168 nodos, 3 capítulos, 4 documentos, 6 decisiones, 2 finales |
| `Assets/Scripts/VNManager.cs` | Estados, flujo, teclado, guardado y opciones |
| `Assets/Scripts/StageController.cs` | Fondos, tinte y sprites |
| `Assets/Scripts/DialogueUI.cs` | Máquina de escribir, nombre, retrato, documento y decisiones |
| `Assets/Scripts/HUDController.cs` | Capítulo, reloj, pausa y avisos |
| `Assets/Scripts/ProceduralAudio.cs` | Música ambiental y tecleo sintetizados |
| `Assets/Scripts/ForensicFolder3D.cs` | Expediente forense en 3D |
| `Assets/Editor/BuildVNScene.cs` | Generador de la escena |
| `Assets/Generated/` | Materiales y malla que crea el generador |

Controles: clic, Espacio o Enter para avanzar; Esc para pausar o volver; flechas o W/S en los menús.

Reconstruir la escena reemplaza `MainScene.unity`: los cambios hechos a mano en ella se pierden.

## Diferencias con la versión web

- Texto con `UnityEngine.UI.Text`. TextMeshPro está en el manifest, pero no se usa; así no hay que
  importar *TMP Essentials*.
- Sin espaciado entre letras ni desenfoques (`backdrop-filter`, destello del final): se aproximan.
- Las fuentes originales son opcionales (ver `Assets/Fonts/LEEME.txt`).
- El expediente 3D es el modelo de respaldo del HTML, hecho con primitivas. No se cargan `.glb`.
- Los retratos del inspector se extraen, pero no se muestran (el original tampoco los usa).
- La música sintetizada no funciona en compilaciones WebGL (`OnAudioFilterRead`).
- Las partidas del navegador no se transfieren a Unity.

## Estado de las pruebas

No se ha abierto en el editor de Unity. Se comprobó:
- Los scripts compilan en modo C# 9 contra declaraciones sustitutas de la API de Unity.
- `StoryData.cs` coincide campo por campo con el guion original (0 diferencias).
- Todos los nodos son alcanzables y los 2 finales se pueden completar.
- La síntesis de audio produce señal válida y sin saturación.
- Los PNG se generan con `extract_assets.py` y los referenciados por el generador existen.

Pendiente de revisar en Unity: disposición visual, interacción y sonido.
