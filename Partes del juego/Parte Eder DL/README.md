# Espejo Roto

Subo mi versión del juego y anexo el HTML del juego.

Espejo Roto es una novela visual de misterio. Esta versión es la migración del juego web (Espejo_Roto_v6.html) a un proyecto de Unity con scripts en C#, sin plugins de terceros.

Estado: la versión de Unity todavía no se ha probado en el editor.

Archivos
Archivo o carpeta	Contenido
Espejo_Roto_v6.html	Juego original en HTML. Se abre con el navegador
Assets/Scripts/	Lógica del juego e historia en C#
Assets/Editor/	Generador automático de la escena
Assets/Sprites/	Fondos, personajes, retratos e interfaz en PNG
Assets/Shaders/	Ajuste de brillo
Assets/Audio/ y Assets/Fonts/	Instrucciones para agregar música y fuentes opcionales
Packages/ y ProjectSettings/	Configuración del proyecto de Unity
extract_assets.py	Script que extrae las imágenes del HTML
Contenido del juego
Historia con 3 capítulos, 168 nodos de diálogo, 4 documentos, 6 decisiones y 2 finales.
Nombre del inspector escrito por el jugador.
Menú principal, menú de pausa, historial, perfiles y créditos.
3 ranuras de guardado.
Opciones de brillo, color del narrador, velocidad del texto y volumen.
Texto con efecto de máquina de escribir.
Fondos con transición, tintes de escena y personajes animados.
Música ambiental y sonido de tecleo generados por código.
Expediente forense en 3D.
Cómo jugar la versión HTML

Abre Espejo_Roto_v6.html en tu navegador. Las fuentes y el expediente en 3D se cargan desde internet.

Cómo abrir la versión de Unity

Requisitos: Unity Hub y Unity 2022.3 LTS.

Opcional: regenera las imágenes. Los PNG ya están incluidos. Para volver a crearlos necesitas Python 3. Con el HTML en la carpeta principal del proyecto, ejecuta:
pip install Pillow resvg-py
python extract_assets.py
En Unity Hub, selecciona Add > Add project from disk y elige la carpeta del proyecto. Si pide la versión 2022.3.50f1 y tienes otra 2022.3, selecciona la tuya.
Espera a que termine la importación. Debe abrirse Assets/Scenes/MainScene.unity. Pon la vista Game en 16:9 y presiona Play.

Si la escena no aparece, usa el menú Espejo Roto > Construir Escena. Al reconstruirla se reemplazan los cambios hechos a mano en MainScene.unity.

Controles en Unity
Acción	Control
Avanzar el diálogo o completar el texto	Clic, Espacio o Enter
Elegir una decisión	Clic
Moverse por los menús principal y de pausa	Ratón, flechas o W / S
Pausar o volver	Esc
Diferencias entre la versión de Unity y la web
Usa el texto de Unity UI. TextMeshPro está incluido en el proyecto, pero no se utiliza.
Sin las fuentes originales, usa fuentes del sistema (ver Assets/Fonts/LEEME.txt).
No tiene espaciado entre letras ni desenfoques. El destello del final es una aproximación.
El expediente en 3D está recreado con figuras básicas de Unity.
La música y el tecleo generados por código no funcionan al exportar a WebGL.
Las partidas guardadas en el navegador no pasan a Unity.
Pruebas

Comprobado:

La historia en C# coincide con la del HTML en los datos de sus 168 nodos (0 diferencias).
Todos los nodos son alcanzables en las rutas de la historia, incluidos los 2 finales.
El código compila en C# 9 con una simulación de la API de Unity.
Los 5 ambientes musicales generan señal sin saturar.
Las imágenes se extraen y no falta ninguna de las que pide la escena.

Pendiente de probar en Unity:

Importación del proyecto y creación de la escena.
Posición de la interfaz y expediente en 3D.
Botones, guardado y carga.
Cómo se escuchan la música y el tecleo.
Créditos
Luis Ángel Martínez Mendez
Rubí Yazmin Saborido Hernández
Natalia Monserrat Hernandez Munguía
Sara Michelle De La Cruz Esteban
Eder Ulises Dionisio Lucas