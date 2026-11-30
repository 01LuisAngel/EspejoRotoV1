// GENERADO automáticamente a partir del <script> de Espejo_Roto_v6.html.
// 168 nodos de diálogo. {n} = nombre que escribe el jugador.
using System;
using System.Collections.Generic;

namespace EspejoRoto
{
    /// <summary>Opción de una decisión.</summary>
    [Serializable]
    public class ChoiceData
    {
        public string text;
        public string target;
        public string flag;

        public ChoiceData() { }

        public ChoiceData(string text, string target, string flag)
        {
            this.text = text;
            this.target = target;
            this.flag = flag;
        }
    }

    /// <summary>Un nodo del guion: una línea, un mensaje o un documento.</summary>
    [Serializable]
    public class StoryNode
    {
        public string id;
        public string label;
        public string speaker;       // vacío = narración
        public string portrait;      // "D", "A", "T" (el inspector no tiene retrato)
        public int expression;       // índice del retrato
        public string text;
        public string document;      // si no está vacío, se muestra como hoja de informe
        public string chapter;
        public string background;
        public string tone;          // "warm", "cold", "none"
        public bool changesSprites;  // distingue "sin cambios" de "quitar todos"
        public string sprites;       // combinación de "D", "A", "X"
        public bool showObject;      // expediente forense en 3D
        public string music;
        public string next;
        public string ifFlag;
        public string ifTarget;
        public ChoiceData[] choices;
        public string endTitle;
        public string endText;

        public bool IsDocument => !string.IsNullOrEmpty(document);
        public bool IsEnding => !string.IsNullOrEmpty(endTitle);
        public bool HasChoices => choices != null && choices.Length > 0;
    }

    [Serializable]
    public class ChapterData
    {
        public string title;
        public string startNode;

        public ChapterData() { }

        public ChapterData(string title, string startNode)
        {
            this.title = title;
            this.startNode = startNode;
        }
    }

    /// <summary>Colores por personaje. textHex vacío = color de narrador elegido en Opciones.</summary>
    [Serializable]
    public class CharacterStyle
    {
        public string textHex;
        public string accentHex;

        public CharacterStyle(string textHex, string accentHex)
        {
            this.textHex = textHex;
            this.accentHex = accentHex;
        }
    }

    public static class StoryData
    {
        public const string FirstNodeId = "n0";
        public const string InspectorTitle = "Inspector {n}";
        public const string DefaultBackground = "cabana";
        public const string DefaultTone = "cold";
        public const string DocumentMusic = "forense";
        public const string MenuMusic = "";

        public static readonly CharacterStyle Narrator = new CharacterStyle("", "#b8935a");
        public static readonly CharacterStyle Inspector = new CharacterStyle("#cfe8ff", "#6fb4ee");
        public static readonly CharacterStyle OtherCharacter = new CharacterStyle("#e7e2f5", "#a898d6");

        private static readonly Dictionary<string, CharacterStyle> NamedStyles = new Dictionary<string, CharacterStyle>
        {
            { "Carlton Douglas", new CharacterStyle("#ffd9a8", "#e08a3c") },
            { "Alina", new CharacterStyle("#d4f0c4", "#86c46a") },
            { "Forense", new CharacterStyle("#c9f1ee", "#4fc3bb") }
        };

        public static CharacterStyle StyleFor(StoryNode node)
        {
            if (string.IsNullOrEmpty(node.speaker)) return Narrator;
            if (node.portrait == "T") return Inspector;
            const string prefix = "Mensaje de ";
            string name = node.speaker.StartsWith(prefix) ? node.speaker.Substring(prefix.Length) : node.speaker;
            return NamedStyles.TryGetValue(name, out CharacterStyle style) ? style : OtherCharacter;
        }

        public static string DefaultMusicFor(string background)
        {
            switch (background)
            {
                case "cabana":
                case "cafe":
                case "tarde":
                case "pueblo": return "investigacion";
                case "inv":
                case "sala": return "oficina";
                case "noche":
                case "hospital": return "suspenso";
                default: return "";
            }
        }

        public static readonly ChapterData[] Chapters =
        {
            new ChapterData("Capítulo 1 · El asesinato", "n0"),
            new ChapterData("Capítulo 2 · Conociendo a Alina", "n50"),
            new ChapterData("Capítulo 3 · La verdad", "n132")
        };

        private static Dictionary<string, StoryNode> index;

        public static StoryNode Get(string id)
        {
            if (index == null)
            {
                index = new Dictionary<string, StoryNode>(Nodes.Length);
                foreach (StoryNode node in Nodes) index[node.id] = node;
            }
            return !string.IsNullOrEmpty(id) && index.TryGetValue(id, out StoryNode found) ? found : null;
        }

        public static readonly StoryNode[] Nodes =
        {
            new StoryNode
            {
                id = "n0",
                text = "Se reportó un asesinato a las afueras de la ciudad, cerca de las montañas, en una cabaña, aproximadamente a las 15:00. El cuerpo de un hombre adulto fue encontrado por su propio hijo.",
                chapter = "Capítulo 1 · El asesinato",
                background = "cabana",
                tone = "cold",
                changesSprites = true,
                sprites = "X",
                next = "n1"
            },
            new StoryNode
            {
                id = "n1",
                text = "Ahora debes ir al lugar de los hechos para averiguar qué sucedió. Busca al hijo del difunto y habla con él.",
                choices = new[]
                {
                    new ChoiceData("Ir al lugar de los hechos", "n2", "")
                }
            },
            new StoryNode
            {
                id = "n2",
                label = "e1",
                text = "Ya en la escena del crimen, ves a Douglas hablando con un oficial y te acercas a él.",
                tone = "warm",
                changesSprites = true,
                sprites = "D",
                next = "n3"
            },
            new StoryNode
            {
                id = "n3",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Supongo que usted es el inspector que llevará el caso de mi padre. Un gusto, mi nombre es Carlton Douglas.",
                next = "n4"
            },
            new StoryNode
            {
                id = "n4",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Sí, soy {n}. Lamento mucho su situación; estoy aquí para investigar lo sucedido y espero contar con su apoyo.",
                next = "n5"
            },
            new StoryNode
            {
                id = "n5",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Por supuesto, aunque no sé si yo sea de mucha ayuda.",
                next = "n6"
            },
            new StoryNode
            {
                id = "n6",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "No se preocupe, cualquier cosa ayuda en estos casos. Mañana por la mañana podría pasar a verme; estaré en las salas de investigación.",
                next = "n7"
            },
            new StoryNode
            {
                id = "n7",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Claro, inspector. Hasta mañana.",
                next = "n8"
            },
            new StoryNode
            {
                id = "n8",
                text = "Douglas se fue y te quedaste a supervisar. No había huellas, manchas de sangre ni armas: solo un hombre sin vida dentro de una cabaña. Decidiste irte.",
                tone = "cold",
                changesSprites = true,
                sprites = "",
                next = "n9"
            },
            new StoryNode
            {
                id = "n9",
                text = "A la mañana siguiente, en tu oficina, hay sobre el escritorio un expediente con la información forense del difunto.",
                background = "inv",
                showObject = true,
                next = "n10"
            },
            new StoryNode
            {
                id = "n10",
                document = "INFORME FORENSE\n\nExpediente: 54862 · Edad: 59 años · Género: hombre\nHora de muerte: entre las 13:00 y las 14:00\nCausa: ataque cardiaco. Sin heridas de arma blanca, cortes ni golpes.\nEncontrado sin vida en su silla, con ojos y boca abiertos y las manos caídas.\nLa autopsia indica causas naturales: infarto repentino.\nHeridas externas: es un poco raro, pero se observan pequeñas marcas en el cuello.",
                next = "n11"
            },
            new StoryNode
            {
                id = "n11",
                text = "Cerraste el informe y empezaste a dudar: ¿marcas en el cuello en una muerte natural? Recordaste que el hijo vendría a verte y fuiste a la sala de interrogatorios.",
                next = "n12"
            },
            new StoryNode
            {
                id = "n12",
                text = "Viste a Douglas en la puerta y se acercó a ti. Te pareció raro que te saludara con tanto entusiasmo, dado el proceso por el que pasaba.",
                background = "sala",
                tone = "warm",
                changesSprites = true,
                sprites = "D",
                next = "n13"
            },
            new StoryNode
            {
                id = "n13",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Inspector {n}, supongo que estoy aquí para hacer mi declaración de lo que vi, ¿no es así?",
                next = "n14"
            },
            new StoryNode
            {
                id = "n14",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Así es, entremos.",
                next = "n15"
            },
            new StoryNode
            {
                id = "n15",
                text = "Una vez dentro, Douglas cambió su tono de voz; parecía más… consciente.",
                next = "n16"
            },
            new StoryNode
            {
                id = "n16",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Adelante, puedes preguntar lo que quieras. Te diré todo lo que vi… yo también quiero que mi padre descanse tranquilo.",
                choices = new[]
                {
                    new ChoiceData("Preguntarle qué es lo que vio", "n17", ""),
                    new ChoiceData("Preguntarle primero cómo se encuentra", "n18", "how")
                }
            },
            new StoryNode
            {
                id = "n17",
                label = "v1",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Qué es lo que viste cuando llegaste?",
                next = "n21"
            },
            new StoryNode
            {
                id = "n18",
                label = "h1",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Te encuentras bien?",
                next = "n19"
            },
            new StoryNode
            {
                id = "n19",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "Pues no puedo decir que bien, pero tampoco que mal. Estoy en shock; aún no proceso cómo es que mi padre murió. Apenas hablamos hace dos días y hoy… él… ya no está.",
                next = "n20"
            },
            new StoryNode
            {
                id = "n20",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Lo lamento mucho, es una verdadera tragedia, pero debo preguntarte: ¿qué es lo que viste?",
                next = "n21"
            },
            new StoryNode
            {
                id = "n21",
                label = "mono",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "Estaba muy feliz porque vería a mi padre después de mucho tiempo. Me mudé hace años y no había podido visitarlo, hasta que me llamó para mostrarme cómo había remodelado nuestra cabaña. Sonaba tan entusiasmado que pedí permiso en mi trabajo, tomé las llaves de mi auto y manejé hasta allá.",
                tone = "cold",
                next = "n22"
            },
            new StoryNode
            {
                id = "n22",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "Grité desde afuera esperando que saliera, pero no fue así. Me acerqué despacio y la puerta estaba abierta. Vi a mi padre sentado; le hablé y no respondió… cuando estuve frente a él supe que no respiraba. Estaba… muerto. Discúlpeme, fue una impresión muy fuerte… necesito salir a tomar aire.",
                ifFlag = "how",
                ifTarget = "n29",
                choices = new[]
                {
                    new ChoiceData("Permitirle salir un momento", "n23", ""),
                    new ChoiceData("Seguir preguntando", "n25", "")
                }
            },
            new StoryNode
            {
                id = "n23",
                label = "let",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Puedes salir un momento si gustas; con lo que me contaste es suficiente, al menos por ahora. Ya puedes irte.",
                tone = "warm",
                next = "n24"
            },
            new StoryNode
            {
                id = "n24",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Gracias, inspector. Nos vemos; espero que mi declaración le sirva.",
                next = "n31"
            },
            new StoryNode
            {
                id = "n25",
                label = "mas",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Claro, pero antes dime, ¿no hay nada más que hayas visto? Alguien saliendo de la cabaña, un ruido sospechoso, una carta, alguien que amenazara a tu padre…",
                tone = "warm",
                next = "n26"
            },
            new StoryNode
            {
                id = "n26",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "No… solo la puerta abierta. Mi padre no me hablaba de sus negocios, pero sé que no se hacía enemigos; más bien lo querían y admiraban, incluyéndome a mí.",
                next = "n27"
            },
            new StoryNode
            {
                id = "n27",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Está bien, con eso es suficiente. Si más adelante requiero tu ayuda, te contactaré.",
                next = "n28"
            },
            new StoryNode
            {
                id = "n28",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Claro, inspector. Estaré a sus órdenes.",
                next = "n31"
            },
            new StoryNode
            {
                id = "n29",
                label = "fin2",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Veo que sigue siendo impactante para ti; podemos dejarlo hasta aquí. Gracias por venir a declarar; si necesito algo te contactaré.",
                tone = "warm",
                next = "n30"
            },
            new StoryNode
            {
                id = "n30",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Está bien, inspector. No dude en llamarme si encuentra algo.",
                next = "n31"
            },
            new StoryNode
            {
                id = "n31",
                label = "cl",
                text = "Cuando Douglas se fue, sentiste pena por él y supiste que debías encontrar la verdad. Alguien con una vida tan buena, que se llevaba bien con su familia, ¿podía morir así? Las marcas en el cuello te dejaban mucho en qué pensar.",
                background = "inv",
                tone = "cold",
                changesSprites = true,
                sprites = "",
                next = "n32"
            },
            new StoryNode
            {
                id = "n32",
                text = "Armaste tu espacio de investigación con fotos y documentos de su familia, amigos y socios. Pasó una semana sin hallar nada raro; quizá solo buscabas un pelo en la sopa… hasta que recibiste un mensaje.",
                music = "suspenso",
                next = "n33"
            },
            new StoryNode
            {
                id = "n33",
                speaker = "Mensaje de Douglas",
                text = "Inspector, lamento ser inoportuno tan temprano, pero creo que encontré algo. ¿Podría venir al café a las 10:00 am? Se lo agradecería mucho.",
                next = "n34"
            },
            new StoryNode
            {
                id = "n34",
                text = "El mensaje reanimó tu instinto de detective. Tomaste tu gabardina y fuiste al café.",
                next = "n35"
            },
            new StoryNode
            {
                id = "n35",
                text = "Entraste, buscaste con la mirada y viste a Douglas.",
                background = "cafe",
                tone = "warm",
                changesSprites = true,
                sprites = "D",
                next = "n36"
            },
            new StoryNode
            {
                id = "n36",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Inspector, un gusto. Puede sentarse.",
                next = "n37"
            },
            new StoryNode
            {
                id = "n37",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Y dime, ¿qué es eso que querías decirme?",
                next = "n38"
            },
            new StoryNode
            {
                id = "n38",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "Verá, inspector, esto puede ser difícil de creer pero… soñé con mi padre. Él no murió de causa natural: lo asesinaron.",
                next = "n39"
            },
            new StoryNode
            {
                id = "n39",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿De qué hablas?",
                next = "n40"
            },
            new StoryNode
            {
                id = "n40",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "Estoy casi seguro. Él quiere que se sepa la verdad; usted tiene que investigar más a fondo, su muerte no se debe quedar así.",
                next = "n41"
            },
            new StoryNode
            {
                id = "n41",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Entiendo, pero es muy normal que los familiares sueñen con sus difuntos; eso no significa que lo que les digan sea real.",
                next = "n42"
            },
            new StoryNode
            {
                id = "n42",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "¿Entonces cerrará el caso así, sin más?",
                next = "n43"
            },
            new StoryNode
            {
                id = "n43",
                text = "Douglas se veía tan afectado que, en vez de cerrar el caso, decidiste buscar más a fondo.",
                music = "suspenso",
                next = "n44"
            },
            new StoryNode
            {
                id = "n44",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Ahora que lo dice, también he pensado que algo no cuadra. Por eso seguiré investigando.",
                next = "n45"
            },
            new StoryNode
            {
                id = "n45",
                text = "Al decirlo, Douglas te miró distinto, como si analizara por qué no retrocediste; incluso pareció molestarle. Pero en cuanto lo miraste, te lanzó una pequeña sonrisa, te agradeció y se marchó. Solo escuchaste la puerta del café cerrarse.",
                tone = "cold",
                next = "n46"
            },
            new StoryNode
            {
                id = "n46",
                text = "Pasó un mes y seguías sin pistas. Pero un día llegó algo importante: un nuevo archivo forense.",
                background = "inv",
                changesSprites = true,
                sprites = "",
                showObject = true,
                next = "n47"
            },
            new StoryNode
            {
                id = "n47",
                document = "REGISTRO FORENSE\n\nHemos hallado ADN en las uñas del cadáver que no pertenece a él. Por ahora desconocemos al dueño; en cuanto tengamos los resultados se los haremos llegar.",
                next = "n48"
            },
            new StoryNode
            {
                id = "n48",
                text = "El archivo no solo confirmaba tus sospechas: revelaba una conexión personal. La pantalla se funde a negro con el tic-tac de un reloj: el juego ha comenzado para ti.",
                next = "n49"
            },
            new StoryNode
            {
                id = "n49",
                text = "«No era un homicidio común. Y quienquiera que le haya hecho esto, sabía exactamente cómo borrar sus huellas… hasta ahora.»",
                next = "n50"
            },
            new StoryNode
            {
                id = "n50",
                text = "Había pasado un mes desde la muerte del padre de Douglas y seguías investigando. Para esa época, sacar pruebas de ADN tardaba meses: primero la espera en el laboratorio y luego más pruebas. Aun así, no perdiste la fe.",
                chapter = "Capítulo 2 · Conociendo a Alina",
                background = "inv",
                tone = "cold",
                next = "n51"
            },
            new StoryNode
            {
                id = "n51",
                text = "La viuda seguía decaída y Douglas se había mudado con su madre para no dejarla sola. Te fuiste haciendo cercano a él. A veces lo notabas indiferente, como si la muerte de su padre no le hubiera afectado; otras, muy feliz o despreocupado. Pensaste que era tu imaginación: cada quien vive el duelo a su manera.",
                next = "n52"
            },
            new StoryNode
            {
                id = "n52",
                text = "Por eso, cuando canceló su cita de los martes, no te pareció extraño y la pasaron a la siguiente semana.",
                next = "n53"
            },
            new StoryNode
            {
                id = "n53",
                text = "EN LAS MONTAÑAS. Douglas fue a la cabaña de su padre a despejarse y subió por un sendero que conocía, tranquilo y solitario. Antes de llegar a la cima vio a una chica tomando una fotografía del paisaje; era raro, jamás había visto a nadie por ahí.",
                background = "tarde",
                tone = "warm",
                changesSprites = true,
                sprites = "D",
                next = "n54"
            },
            new StoryNode
            {
                id = "n54",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "¿Estás perdida?",
                next = "n55"
            },
            new StoryNode
            {
                id = "n55",
                speaker = "Alina",
                portrait = "A",
                text = "Hola, no, no estoy perdida. Me gusta este sendero porque es más tranquilo, hay menos ruido, ¿sabes? ¿Tú también vienes por aquí?",
                changesSprites = true,
                sprites = "DA",
                next = "n56"
            },
            new StoryNode
            {
                id = "n56",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Así es, aunque… jamás había visto a nadie caminar por este sendero. Creí que solo yo lo había descubierto.",
                next = "n57"
            },
            new StoryNode
            {
                id = "n57",
                speaker = "Alina",
                portrait = "A",
                text = "Pues no fuiste el primero; lo descubrí hace años, cuando era joven. Yo también tengo una cabaña cerca. Soy Alina, y me encanta el senderismo.",
                next = "n58"
            },
            new StoryNode
            {
                id = "n58",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Oh, Alina, qué bonito nombre. Yo soy Douglas, Carlton Douglas. ¿Te parece si subimos juntos?",
                next = "n59"
            },
            new StoryNode
            {
                id = "n59",
                speaker = "Alina",
                portrait = "A",
                text = "Claro, siempre es bueno tener compañía.",
                next = "n60"
            },
            new StoryNode
            {
                id = "n60",
                text = "Subieron hasta la cima y contemplaron el paisaje. Hablaron de sus vidas y Douglas le contó sobre la muerte de su padre, el sueño y la investigación. Alina, conmovida, le ofreció su amistad y su ayuda. Dijo que tenía un primo inspector que podría ayudarles, pero Douglas respondió que ya había un inspector muy bueno en el caso. Se despidieron quedando de verse en el café del pueblo.",
                next = "n61"
            },
            new StoryNode
            {
                id = "n61",
                text = "La semana siguiente, Douglas quedó de verse contigo. Platicaron del caso en el café y, al salir, se encontraron con Alina.",
                background = "cafe",
                tone = "warm",
                changesSprites = true,
                sprites = "DA",
                next = "n62"
            },
            new StoryNode
            {
                id = "n62",
                speaker = "Alina",
                portrait = "A",
                text = "¿Primo? ¿Douglas?",
                next = "n63"
            },
            new StoryNode
            {
                id = "n63",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Ustedes se conocen?",
                next = "n64"
            },
            new StoryNode
            {
                id = "n64",
                speaker = "Alina",
                portrait = "A",
                text = "Sí, nos conocimos en las montañas. Es increíble que tú lleves este caso; justo ese día te recomendé con Douglas sin saber.",
                next = "n65"
            },
            new StoryNode
            {
                id = "n65",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Qué casualidad, no sabía que habías llegado al pueblo, Alina. Debo irme, tengo que arreglar unos archivos. Nos vemos.",
                next = "n66"
            },
            new StoryNode
            {
                id = "n66",
                text = "Te fuiste sorprendido, pero lo más importante te esperaba en la oficina: un sobre que decía «CONFIDENCIAL».",
                background = "inv",
                tone = "cold",
                changesSprites = true,
                sprites = "",
                next = "n67"
            },
            new StoryNode
            {
                id = "n67",
                document = "DEPARTAMENTO DE INVESTIGACIÓN\n\nInspector: hemos recibido sus pruebas para detectar un posible homicidio. Debo avisarle que tardarán 5 meses en revelarse. Si tuviera un sospechoso, podría enviar una muestra de ADN de esa persona y los resultados estarían en una semana. Quedo al pendiente de su respuesta.",
                next = "n68"
            },
            new StoryNode
            {
                id = "n68",
                text = "Te frustraste: era estar a ciegas otra vez. No tenías sospechoso, tus superiores pedían respuestas y Douglas se había vuelto tu amigo; no querías decepcionarlo. Decidiste ir a la cabaña del padre de Douglas: quizá había un documento que no revisaste bien, un trato mal hecho, alguien con ganas de venganza.",
                next = "n69"
            },
            new StoryNode
            {
                id = "n69",
                speaker = "Mensaje de Alina",
                text = "Primo, tengo una gran noticia que darte.",
                next = "n70"
            },
            new StoryNode
            {
                id = "n70",
                speaker = "Mensaje de Alina",
                text = "¡Douglas y yo somos novios!",
                choices = new[]
                {
                    new ChoiceData("Felicitarla", "n71", ""),
                    new ChoiceData("Decirle que es muy pronto", "n72", "")
                }
            },
            new StoryNode
            {
                id = "n71",
                label = "f1",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Felicidades, Alina.",
                next = "n75"
            },
            new StoryNode
            {
                id = "n72",
                label = "f2",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Felicidades… ¿no crees que es muy pronto? Apenas han pasado dos semanas desde que se conocieron.",
                next = "n73"
            },
            new StoryNode
            {
                id = "n73",
                speaker = "Alina",
                portrait = "A",
                text = "Lo sé, pero… él es diferente.",
                next = "n74"
            },
            new StoryNode
            {
                id = "n74",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Está bien, Alina. Te deseo mucha felicidad.",
                next = "n75"
            },
            new StoryNode
            {
                id = "n75",
                label = "f3",
                speaker = "Alina",
                portrait = "A",
                text = "Gracias. Douglas y yo te queríamos invitar a cenar esta noche para festejar.",
                next = "n76"
            },
            new StoryNode
            {
                id = "n76",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Lo siento, Alina, iré a investigar a la cabaña del padre de Douglas y no sé cuánto tardaré.",
                next = "n77"
            },
            new StoryNode
            {
                id = "n77",
                text = "En la cabaña buscaste y leíste archivos: contratos, cartas a amigos, a su esposa, a su hijo… hasta dar con un cajón que no se podía abrir. Mientras intentabas forzarlo, Douglas entró y te asustó.",
                background = "cabana",
                changesSprites = true,
                sprites = "D",
                next = "n78"
            },
            new StoryNode
            {
                id = "n78",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Douglas? ¿Qué haces aquí?",
                next = "n79"
            },
            new StoryNode
            {
                id = "n79",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "¿Tú qué haces aquí?",
                next = "n80"
            },
            new StoryNode
            {
                id = "n80",
                text = "Te pareció extraña la forma en que lo dijo.",
                choices = new[]
                {
                    new ChoiceData("Decirle del cajón para que lo abra", "n81", ""),
                    new ChoiceData("Preguntarle por qué suena molesto", "n84", "")
                }
            },
            new StoryNode
            {
                id = "n81",
                label = "c1",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Vine a investigar un poco, pero encontré este cajón y no puedo abrirlo. Tal vez tú puedas.",
                next = "n82"
            },
            new StoryNode
            {
                id = "n82",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "¿Por qué quieres abrirlo?",
                next = "n83"
            },
            new StoryNode
            {
                id = "n83",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Llegué a la conclusión de que tu padre pudo tener un conflicto con un cliente que buscara vengarse. Me preguntaba si habría un documento aquí, pero el cajón no abre.",
                next = "n85"
            },
            new StoryNode
            {
                id = "n84",
                label = "c2",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Por qué pareces molesto con que viniera? ¿Me ocultas algo o no quieres que vea algo?",
                next = "n85"
            },
            new StoryNode
            {
                id = "n85",
                label = "c3",
                text = "Al oírlo, Douglas cambió su actitud por completo.",
                next = "n86"
            },
            new StoryNode
            {
                id = "n86",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Entiendo, pero no creo que sea así. En cuanto al cajón, ni yo tengo la llave: cuando vinieron a investigar se llevaron todo, incluidas las llaves, que son esas que tú tienes.",
                next = "n87"
            },
            new StoryNode
            {
                id = "n87",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "De verdad, ya lo intenté, pero ninguna sirve.",
                next = "n88"
            },
            new StoryNode
            {
                id = "n88",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Alina me dijo que te invitó a cenar y no aceptaste. Estaba muy emocionada de compartir contigo… vamos un rato. A mí también me gustaría que fueras… amigo.",
                next = "n89"
            },
            new StoryNode
            {
                id = "n89",
                text = "Que Douglas te dijera «amigo» te conmovió, así que aceptaste y dejaste el cajón sin pensarlo.",
                next = "n90"
            },
            new StoryNode
            {
                id = "n90",
                text = "Sin embargo, la duda te acompañó toda la cena. Fuiste a la sala de interrogatorios a buscar los archivos de las pruebas y descubriste que las llaves no las había entregado Douglas, sino su madre.",
                background = "sala",
                tone = "cold",
                changesSprites = true,
                sprites = "",
                next = "n91"
            },
            new StoryNode
            {
                id = "n91",
                text = "No era la primera vez que sentías que Douglas ocultaba algo. Lo citaste en el café de siempre para conseguir un cabello suyo. Al verlo le acariciaste la cabeza y le arrancaste uno sin decirle, guardándolo en tu bolsillo. Él reaccionó a la defensiva.",
                background = "cafe",
                tone = "warm",
                changesSprites = true,
                sprites = "D",
                next = "n92"
            },
            new StoryNode
            {
                id = "n92",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "¿Qué te pasa?",
                next = "n93"
            },
            new StoryNode
            {
                id = "n93",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Nada, solo me nació hacerlo. ¿Te molestó?",
                next = "n94"
            },
            new StoryNode
            {
                id = "n94",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "No, es solo que no me agrada que me toquen la cabeza. Pero bueno, ¿qué querías decirme?",
                next = "n95"
            },
            new StoryNode
            {
                id = "n95",
                text = "No tenías nada que decirle, así que tendrías que inventar algo.",
                choices = new[]
                {
                    new ChoiceData("Decirle la verdad", "n96", ""),
                    new ChoiceData("Mentirle", "n99", "mentira")
                }
            },
            new StoryNode
            {
                id = "n96",
                label = "t1",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Me descubriste, te quité un cabello.",
                next = "n97"
            },
            new StoryNode
            {
                id = "n97",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "¿Para qué lo quieres?",
                next = "n98"
            },
            new StoryNode
            {
                id = "n98",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Solo tenía dudas. Tengo algo que hacer: iré a la cabaña más tarde a abrir el cajón.",
                next = "n100"
            },
            new StoryNode
            {
                id = "n99",
                label = "t2",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Claro, pero acabo de recordar que hoy vendría uno de mis superiores a verme. Debo irme, nos vemos después.",
                next = "n100"
            },
            new StoryNode
            {
                id = "n100",
                label = "t3",
                text = "Douglas no dijo nada; solo te observó hasta perderte de vista. Mandaste la muestra de ADN al laboratorio: solo tocaba esperar una semana. Aun así, esa mirada te dejó helado. Fuiste a la cabaña a abrir el cajón.",
                background = "cabana",
                tone = "cold",
                changesSprites = true,
                sprites = "",
                next = "n101",
                ifFlag = "mentira",
                ifTarget = "n105"
            },
            new StoryNode
            {
                id = "n101",
                expression = 1,
                text = "Douglas llegó también, y su expresión ya no era la de antes.",
                changesSprites = true,
                sprites = "D",
                next = "n102"
            },
            new StoryNode
            {
                id = "n102",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Qué haces aquí?",
                next = "n103"
            },
            new StoryNode
            {
                id = "n103",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Venía a disculparme. No soy muy afectuoso y se me hizo raro, pero de verdad te aprecio, amigo, por todo lo que haces por mi familia.",
                tone = "warm",
                next = "n104"
            },
            new StoryNode
            {
                id = "n104",
                text = "Douglas se veía muy mal, así que saliste con él de la cabaña y caminaron por el sendero secreto.",
                next = "n115"
            },
            new StoryNode
            {
                id = "n105",
                label = "k2",
                expression = 1,
                text = "Douglas llegó también, y te sorprendió, porque nunca le dijiste que irías a la cabaña.",
                changesSprites = true,
                sprites = "D",
                next = "n106"
            },
            new StoryNode
            {
                id = "n106",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Qué haces aquí?",
                next = "n107"
            },
            new StoryNode
            {
                id = "n107",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Alina me dijo que estarías aquí.",
                next = "n108"
            },
            new StoryNode
            {
                id = "n108",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Pero yo no he hablado con Alina.",
                next = "n109"
            },
            new StoryNode
            {
                id = "n109",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Ah, sí… bueno, no hoy. Dijo que cuando no estabas en tu oficina venías aquí a investigar, así que deduje que estarías aquí. En la estación me dijeron que tu superior no llegó.",
                next = "n110"
            },
            new StoryNode
            {
                id = "n110",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Sobre eso… quería decirte que estoy haciendo todo lo posible por resolver el caso de tu padre.",
                next = "n111"
            },
            new StoryNode
            {
                id = "n111",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "¿Solo eso?…",
                next = "n112"
            },
            new StoryNode
            {
                id = "n112",
                text = "Douglas te miraba fijamente.",
                next = "n113"
            },
            new StoryNode
            {
                id = "n113",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Solo eso. ¿Por qué no caminamos? Alina mencionó un sendero con buena vista; ¿me llevas?",
                next = "n114"
            },
            new StoryNode
            {
                id = "n114",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Claro, vamos.",
                next = "n115"
            },
            new StoryNode
            {
                id = "n115",
                label = "k3",
                text = "Caminaron por el sendero hasta que se hizo tarde.",
                background = "tarde",
                tone = "warm",
                changesSprites = true,
                sprites = "D",
                next = "n116"
            },
            new StoryNode
            {
                id = "n116",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Bueno, se hizo tarde. Debo regresar a mi oficina. Nos vemos.",
                background = "pueblo",
                next = "n117"
            },
            new StoryNode
            {
                id = "n117",
                text = "Pasaron los días y te mantuviste alejado de Douglas. A propósito le contabas a Alina los lugares a los que irías, para ver si Douglas aparecía… y así fue: aunque se escondía, lo veías, pero fingías que no.",
                background = "inv",
                tone = "cold",
                changesSprites = true,
                sprites = "",
                next = "n118"
            },
            new StoryNode
            {
                id = "n118",
                text = "Llegó el fin de semana y las pruebas de ADN llegaron a tu oficina.",
                next = "n119"
            },
            new StoryNode
            {
                id = "n119",
                document = "MUESTRA DE LABORATORIO\n\nExpediente: 54862\nPresunto sospechoso de asesinato: Sr. Carlton Douglas\nCoincidencia con el ADN hallado bajo las uñas: 99.999 %",
                music = "revelacion",
                next = "n120"
            },
            new StoryNode
            {
                id = "n120",
                text = "Habías descubierto al asesino, pero necesitabas pruebas para detenerlo. Citaste a Alina en tu oficina.",
                next = "n121"
            },
            new StoryNode
            {
                id = "n121",
                speaker = "Alina",
                portrait = "A",
                text = "Hola, primo, ¿por qué llamaste con tanta urgencia?",
                changesSprites = true,
                sprites = "A",
                next = "n122"
            },
            new StoryNode
            {
                id = "n122",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Necesito que tengas la mente abierta, que me creas y me escuches… necesito tu ayuda.",
                next = "n123"
            },
            new StoryNode
            {
                id = "n123",
                speaker = "Alina",
                portrait = "A",
                text = "Me estás asustando.",
                next = "n124"
            },
            new StoryNode
            {
                id = "n124",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Es sobre Douglas. Mira esto.",
                next = "n125"
            },
            new StoryNode
            {
                id = "n125",
                text = "Le enseñaste la prueba de laboratorio y ella se sorprendió mucho.",
                next = "n126"
            },
            new StoryNode
            {
                id = "n126",
                speaker = "Alina",
                portrait = "A",
                text = "No lo puedo creer… no lo entiendo.",
                next = "n127"
            },
            new StoryNode
            {
                id = "n127",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Lo sé, pero escúchame: corres peligro. Todo lo que yo te digo, él te lo pregunta, ¿no es así? Lo sé porque me ha estado vigilando. ¿Has notado que a veces se comporta extraño?",
                next = "n128"
            },
            new StoryNode
            {
                id = "n128",
                speaker = "Alina",
                portrait = "A",
                text = "Ahora que lo dices, a veces me mira raro; sonríe y da miedo… Y en su departamento hay un lugar donde no me deja entrar. Dice que la casera se lo prohibió y que no tiene llave. Tal vez… tal vez algo haya ahí.",
                next = "n129"
            },
            new StoryNode
            {
                id = "n129",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Crees que puedas entrar e investigar? Recuerda no decirle nada a Douglas.",
                next = "n130"
            },
            new StoryNode
            {
                id = "n130",
                speaker = "Alina",
                portrait = "A",
                text = "Claro, no te preocupes. Te llamaré cuando tenga algo.",
                next = "n131"
            },
            new StoryNode
            {
                id = "n131",
                text = "Alina se fue con Douglas mientras tú esperabas su llamada.",
                changesSprites = true,
                sprites = "",
                next = "n132"
            },
            new StoryNode
            {
                id = "n132",
                text = "Habían pasado tres horas desde que Alina se marchó y no llamaba. Intentaste llamarla, pero nunca contestó, así que fuiste al departamento de Douglas.",
                chapter = "Capítulo 3 · La verdad",
                background = "cabana",
                tone = "cold",
                music = "suspenso",
                next = "n133"
            },
            new StoryNode
            {
                id = "n133",
                text = "Entraste a la habitación que mencionó Alina; la puerta estaba abierta.",
                next = "n134"
            },
            new StoryNode
            {
                id = "n134",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Ese soy yo… Douglas sí estaba investigando, pero no sobre su padre: me investigaba a mí.",
                music = "revelacion",
                next = "n135"
            },
            new StoryNode
            {
                id = "n135",
                text = "Douglas guardaba documentos que nunca mostró: fotografías tuyas y de Alina, y los lugares que visitabas. Alina no estaba; dedujiste que estarían en la cabaña y fuiste hacia allá.",
                next = "n136",
                ifFlag = "mentira",
                ifTarget = "n158"
            },
            new StoryNode
            {
                id = "n136",
                text = "Ibas manejando por la carretera oscura, con tus luces como única guía, cuando ves a Alina salir del bosque, corriendo y herida. Frenas, pero sientes que chocaste con algo.",
                background = "noche",
                tone = "cold",
                next = "n137"
            },
            new StoryNode
            {
                id = "n137",
                text = "Bajas y ves que es Douglas. Te acercas a Alina.",
                changesSprites = true,
                sprites = "A",
                next = "n138"
            },
            new StoryNode
            {
                id = "n138",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Estás bien?",
                next = "n139"
            },
            new StoryNode
            {
                id = "n139",
                speaker = "Alina",
                portrait = "A",
                text = "Sí. Llevémoslo a la comisaría antes de que despierte.",
                next = "n140"
            },
            new StoryNode
            {
                id = "n140",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Bien, vamos.",
                next = "n141"
            },
            new StoryNode
            {
                id = "n141",
                text = "En la sala de interrogatorios, Douglas confesó todo: dijo dónde estaban las pruebas y la llave del cajón. Lo dejaste ahí y regresaste a la cabaña.",
                background = "sala",
                changesSprites = true,
                sprites = "D",
                music = "revelacion",
                next = "n142"
            },
            new StoryNode
            {
                id = "n142",
                text = "Abriste el cajón y encontraste los guantes y la bolsa con la que Douglas asesinó a su padre, junto con otros objetos como evidencia.",
                background = "cabana",
                changesSprites = true,
                sprites = "",
                next = "n143"
            },
            new StoryNode
            {
                id = "n143",
                text = "En la comisaría entregaste todas las pruebas, pero a Douglas no podían encarcelarlo: padecía trastorno delirante y paranoide de la personalidad. Lo llevaron a un hospital psiquiátrico y fuiste a verlo.",
                background = "hospital",
                next = "n144"
            },
            new StoryNode
            {
                id = "n144",
                text = "Al entrar, Douglas sonreía falsamente mientras te observaba.",
                changesSprites = true,
                sprites = "D",
                next = "n145"
            },
            new StoryNode
            {
                id = "n145",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Vaya, inspector: para ser el mejor, le llevó tiempo descubrirme.",
                next = "n146"
            },
            new StoryNode
            {
                id = "n146",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Por qué lo hiciste?",
                next = "n147"
            },
            new StoryNode
            {
                id = "n147",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "¿Por qué lo hice?… yo… no lo sé.",
                next = "n148"
            },
            new StoryNode
            {
                id = "n148",
                text = "Te pareció raro: sonaba «sincero». Pero entonces sonrió y habló.",
                next = "n149"
            },
            new StoryNode
            {
                id = "n149",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "Siempre intenté ser un buen hijo, pero mi papá nunca estaba satisfecho conmigo. Decía que era débil, frágil, que solo quería estar en los brazos de mi madre. Siempre me tocaba la cabeza y decía que tenía que ser un buen cachorro. Nunca quise ser un perro, así que por años observé sin decir nada.",
                next = "n150"
            },
            new StoryNode
            {
                id = "n150",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Al graduarme me mudé y construí mi plan. Dejé de hablarles y entonces ellos me buscaron. Mi padre quería que fuéramos a cazar, aunque yo lo odiaba; por eso descubrí el sendero: ahí huía de él. Ese día llegué y estaba leyendo. Regresé a mi camioneta, tomé los guantes y la bolsa, y lo asfixié. Sus ojos me miraban con clemencia, la que él nunca me dio.",
                next = "n151"
            },
            new StoryNode
            {
                id = "n151",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "El sueño lo inventé yo. Pensé que así te irías, pero decidiste quedarte, y necesitaba deshacerme de ti. Te investigué, encontré a tu querida prima Alina y fingí encontrarla por casualidad. Fingí mucho, hasta amarla. Nunca le dijiste de la prueba, así que cuando fue a mi departamento me escondí y la capturé. La llevé a la cabaña y estaba por matarla, pero me recordaba a mi madre, y esa distracción me costó caro. La maldita escapó… y luego llegaste tú.",
                next = "n152"
            },
            new StoryNode
            {
                id = "n152",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Aunque te lo haya dicho todo, no podrás hacer nada. Me quedaré en este hospital y gozaré de la tranquilidad.",
                next = "n153"
            },
            new StoryNode
            {
                id = "n153",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Estás seguro?",
                next = "n154"
            },
            new StoryNode
            {
                id = "n154",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "No puedes hacer nada.",
                next = "n155"
            },
            new StoryNode
            {
                id = "n155",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "Todo lo que dijiste está en esta grabadora. Espero que también te diviertas en la cárcel… hasta nunca, amigo.",
                next = "n156"
            },
            new StoryNode
            {
                id = "n156",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "Qué… no… espera…",
                next = "n157"
            },
            new StoryNode
            {
                id = "n157",
                text = "Te fuiste, entregaste toda la evidencia y cerraron el caso. Dejaste el pueblo para empezar un nuevo trabajo.",
                tone = "warm",
                changesSprites = true,
                sprites = "",
                endTitle = "FIN · Final bueno",
                endText = "Descubriste la verdad y Douglas pagó por lo que hizo."
            },
            new StoryNode
            {
                id = "n158",
                label = "malo",
                text = "Fuiste a la cabaña y la puerta estaba abierta. Al entrar viste a Alina sin vida, y cuando ibas a irte, Douglas estaba detrás de ti.",
                background = "cabana",
                tone = "cold",
                changesSprites = true,
                sprites = "D",
                music = "suspenso",
                next = "n159"
            },
            new StoryNode
            {
                id = "n159",
                speaker = "Carlton Douglas",
                portrait = "D",
                expression = 1,
                text = "Qué bueno que te uniste a nosotros, amigo.",
                next = "n160"
            },
            new StoryNode
            {
                id = "n160",
                speaker = "Inspector {n}",
                portrait = "T",
                text = "¿Qué hiciste, Douglas? Ella te amaba.",
                next = "n161"
            },
            new StoryNode
            {
                id = "n161",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "¿Me amaba? Entonces, ¿por qué me traicionó? Merecía morir… igual que tú.",
                next = "n162"
            },
            new StoryNode
            {
                id = "n162",
                text = "Pelearon, pero él te hirió. Como pudiste lo pateaste y lo derribaste, y saliste corriendo hacia el sendero. Douglas te perseguía; estabas herido y no conocías bien el lugar.",
                next = "n163"
            },
            new StoryNode
            {
                id = "n163",
                text = "Llegaste a la cima. La oscuridad no te dejaba ver nada y Douglas apareció detrás de ti.",
                background = "noche",
                changesSprites = true,
                sprites = "",
                next = "n164"
            },
            new StoryNode
            {
                id = "n164",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Dulces sueños, AMIGO.",
                changesSprites = true,
                sprites = "D",
                next = "n165"
            },
            new StoryNode
            {
                id = "n165",
                text = "Te arrojó por el acantilado. Así moriste.",
                next = "n166"
            },
            new StoryNode
            {
                id = "n166",
                speaker = "Carlton Douglas",
                portrait = "D",
                text = "Ja, lo sabía: tú también mentiste.",
                changesSprites = true,
                sprites = "D",
                next = "n167"
            },
            new StoryNode
            {
                id = "n167",
                text = "Douglas escondió el cuerpo de Alina, limpió todo y escribió una carta en la que el inspector decía que no había pruebas de que el señor Douglas hubiera sido asesinado, y cerraba el caso. No pudiste resolverlo; moriste, y Douglas siguió… quizá eliminando a quien no estuviera con él.",
                changesSprites = true,
                sprites = "",
                endTitle = "FIN · Final malo",
                endText = "Mentirle a Douglas te costó la vida."
            }
        };
    }
}
