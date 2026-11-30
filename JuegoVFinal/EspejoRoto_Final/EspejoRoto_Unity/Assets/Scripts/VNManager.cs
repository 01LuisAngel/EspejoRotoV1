using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace EspejoRoto
{
    public enum GameState
    {
        Title,
        Playing,
        Choice,
        TextInput,
        Pause,
        Ending
    }

    /// <summary>Máquina de estados, flujo de la historia, entrada y menús.</summary>
    public class VNManager : MonoBehaviour
    {
        public StageController stage;
        public DialogueUI dialogue;
        public HUDController hud;
        public OverlayScreens screens;
        public ProceduralAudio audioDirector;
        public ForensicFolder3D folder;
        public MenuSelector titleMenu;
        public MenuSelector pauseMenu;

        public GameState State { get; private set; } = GameState.Title;

        private SaveData data = new SaveData();
        private StoryNode current;
        private OverlayId overlay = OverlayId.None;
        private bool savingMode;
        private bool musicPaused;
        private float brightness = 100f;
        private int narratorSwatch;
        private float clockAccumulator;
        private int lastNavigationFrame = -1;

        /// <summary>Verdadero cuando el juego avanza (sin menús abiertos).</summary>
        private bool IsLive => (State == GameState.Playing || State == GameState.Choice) && overlay == OverlayId.None;

        private void Start()
        {
            Application.targetFrameRate = 60;
            dialogue.Initialize();
            dialogue.CanType = () => IsLive;
            dialogue.TypingFinished += OnTypingFinished;
            dialogue.CharacterTyped += audioDirector.TypeKey;
            dialogue.SpeedIndex = SaveSystem.TextSpeed;
            screens.Initialize();
            screens.PaintDetective(SaveSystem.RevealSeen);
            ToTitle();
        }

        private void OnDestroy()
        {
            if (dialogue == null) return;
            dialogue.TypingFinished -= OnTypingFinished;
            if (audioDirector != null) dialogue.CharacterTyped -= audioDirector.TypeKey;
        }

        private void Update()
        {
            clockAccumulator += Time.unscaledDeltaTime;
            while (clockAccumulator >= 1f)
            {
                clockAccumulator -= 1f;
                if (IsLive) data.playSeconds++;
                hud.SetClock(data.playSeconds);
            }
            HandleKeyboard();
        }

        // ------------------------------------------------------------------ entrada
        private void HandleKeyboard()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Escape();
                return;
            }

            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            bool space = Input.GetKeyDown(KeyCode.Space);

            if (overlay == OverlayId.Name)
            {
                if (enter && lastNavigationFrame != Time.frameCount) StartNewGame();
                return;
            }
            if (overlay != OverlayId.None) return;

            MenuSelector menu = State == GameState.Title ? titleMenu : State == GameState.Pause ? pauseMenu : null;
            if (menu != null)
            {
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) menu.Step(1);
                else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) menu.Step(-1);
                else if (enter || space)
                {
                    lastNavigationFrame = Time.frameCount;
                    menu.ActivateSelected();
                }
                return;
            }

            if (enter || space) Advance();
        }

        private void Escape()
        {
            if (overlay != OverlayId.None) CloseOverlay();
            else if (State == GameState.Pause) Resume();
            else if (IsLive) Pause();
        }

        /// <summary>Enlazado a los botones desde el Inspector.</summary>
        public void DoAction(string action)
        {
            switch (action)
            {
                case "new": OpenNameScreen(); break;
                case "start": StartNewGame(); break;
                case "cont": ContinueGame(); break;
                case "save": OpenSlots(true); break;
                case "load": OpenSlots(false); break;
                case "pause": Pause(); break;
                case "resume": Resume(); break;
                case "log": OpenLog(); break;
                case "prof": Open(OverlayId.Profiles); break;
                case "opt": OpenOptions(); break;
                case "cred": Open(OverlayId.Credits); break;
                case "quit": Open(OverlayId.Exit); break;
                case "quitYes": Quit(); break;
                case "toTitle": ToTitle(); break;
                case "close": CloseOverlay(); break;
                default: Debug.LogWarning("[Espejo Roto] Acción desconocida: " + action); break;
            }
        }

        // ------------------------------------------------------------------ pantallas
        private void RefreshScreens()
        {
            screens.Apply(State, overlay);
            hud.SetVisible(State != GameState.Title && State != GameState.TextInput);
            hud.SetPauseOpen(State == GameState.Pause && overlay == OverlayId.None);
        }

        private void Open(OverlayId id)
        {
            overlay = id;
            RefreshScreens();
        }

        private void CloseOverlay()
        {
            overlay = OverlayId.None;
            if (State == GameState.TextInput) State = GameState.Title;
            RefreshScreens();
            if (State == GameState.Title) titleMenu.PickFirst();
            else if (State == GameState.Pause) pauseMenu.PickFirst();
        }

        public void ToTitle()
        {
            StopAllCoroutines();
            dialogue.Clear();
            audioDirector.PlayTrack(StoryData.MenuMusic);
            folder.Toggle(false);
            current = null;
            data = new SaveData();
            State = GameState.Title;
            overlay = OverlayId.None;
            stage.SetSprites("", true);
            stage.SetBackground(data.background);
            stage.SetTone(data.tone);
            hud.SetClock(0);
            RefreshTitle();
            RefreshScreens();
            titleMenu.PickFirst();
        }

        private void RefreshTitle()
        {
            SaveData[] slots = SaveSystem.ReadSlots();
            int latest = SaveSystem.LatestSlot(slots);
            titleMenu.SetInteractable("cont", latest >= 0);
            titleMenu.SetInteractable("load", latest >= 0);
            screens.SetSavedLabel(latest >= 0 ? "Partida guardada · " + ChapterName(slots[latest]) : "");
        }

        private static string ChapterName(SaveData slot)
        {
            return string.IsNullOrEmpty(slot.chapter) ? "Capítulo 1" : slot.chapter;
        }

        private void Pause()
        {
            if (State == GameState.Title || State == GameState.TextInput || State == GameState.Ending) return;
            State = GameState.Pause;
            overlay = OverlayId.None;
            RefreshScreens();
            pauseMenu.PickFirst();
        }

        private void Resume()
        {
            if (State != GameState.Pause) return;
            State = dialogue.ChoicesVisible ? GameState.Choice : GameState.Playing;
            overlay = OverlayId.None;
            pauseMenu.ClearSelection();
            RefreshScreens();
        }

        // ------------------------------------------------------------------ partida
        private void OpenNameScreen()
        {
            State = GameState.TextInput;
            lastNavigationFrame = Time.frameCount;
            overlay = OverlayId.Name;
            RefreshScreens();
            screens.ResetNameInput();
        }

        private static string CleanName(string raw)
        {
            var builder = new StringBuilder();
            foreach (char c in raw ?? "")
            {
                UnicodeCategory category = char.GetUnicodeCategory(c);
                bool invisible = category == UnicodeCategory.Control || category == UnicodeCategory.Format;
                if (!invisible && c != '<' && c != '>' && c != '&') builder.Append(c);
            }
            return Regex.Replace(builder.ToString(), @"\s+", " ").Trim();
        }

        private void StartNewGame()
        {
            string playerName = CleanName(screens.nameInput.text);
            if (playerName.Length == 0)
            {
                screens.ShowNameError(true);
                return;
            }
            data = new SaveData { playerName = playerName };
            EnterGame();
        }

        public void OnNameChanged(string value)
        {
            screens.ShowNameError(false);
        }

        private void ContinueGame()
        {
            SaveData[] slots = SaveSystem.ReadSlots();
            int latest = SaveSystem.LatestSlot(slots);
            if (latest < 0) return;
            data = slots[latest].Clone();
            EnterGame();
        }

        private void EnterGame()
        {
            StopAllCoroutines();
            State = GameState.Playing;
            overlay = OverlayId.None;
            titleMenu.ClearSelection();
            pauseMenu.ClearSelection();
            RefreshScreens();
            hud.SetClock(data.playSeconds);
            Show(data.node);
        }

        private string Fill(string template)
        {
            return string.IsNullOrEmpty(template) ? "" : template.Replace("{n}", data.playerName);
        }

        private void Show(string id)
        {
            StoryNode node = StoryData.Get(id);
            if (node == null)
            {
                Debug.LogError("[Espejo Roto] No existe el nodo " + id);
                ToTitle();
                return;
            }

            current = node;
            data.node = id;
            State = GameState.Playing;

            if (!string.IsNullOrEmpty(node.background)) data.background = node.background;
            if (!string.IsNullOrEmpty(node.tone)) data.tone = node.tone;
            if (node.changesSprites) data.sprites = node.sprites ?? "";
            if (!string.IsNullOrEmpty(node.chapter)) data.chapter = node.chapter;
            if (!string.IsNullOrEmpty(node.background)) data.music = StoryData.DefaultMusicFor(node.background);
            if (!string.IsNullOrEmpty(node.music)) data.music = node.music;
            if (string.IsNullOrEmpty(data.music)) data.music = StoryData.DefaultMusicFor(data.background);

            string track = !string.IsNullOrEmpty(node.music) ? node.music
                : node.IsDocument || node.showObject ? StoryData.DocumentMusic
                : data.music;
            audioDirector.PlayTrack(track);

            stage.SetBackground(data.background);
            stage.SetTone(data.tone);
            stage.SetSprites(data.sprites);
            folder.Toggle(node.showObject);
            hud.SetChapter(data.chapter);

            string speaker = Fill(node.speaker);
            string line = Fill(node.text);
            if (node.IsDocument) data.AddLog("Documento", Regex.Replace(node.document, @"\n+", " "));
            else data.AddLog(speaker, line);

            dialogue.ShowNode(node, speaker, line);
        }

        private bool ChoicesSkipped(StoryNode node)
        {
            return !string.IsNullOrEmpty(node.ifFlag) && data.HasFlag(node.ifFlag);
        }

        private void OnTypingFinished()
        {
            if (current == null) return;
            if (current.HasChoices && !ChoicesSkipped(current))
            {
                State = GameState.Choice;
                dialogue.ShowChoices(current.choices);
            }
            else
            {
                dialogue.ShowAdvanceArrow(true);
            }
        }

        /// <summary>Clic en el escenario, Espacio o Enter.</summary>
        public void Advance()
        {
            if (!IsLive || current == null) return;
            if (dialogue.IsTyping)
            {
                dialogue.CompleteTyping();
                return;
            }
            if (State == GameState.Choice) return;

            if (current.IsEnding)
            {
                ShowEnding(current);
                return;
            }
            if (ChoicesSkipped(current))
            {
                Show(current.ifTarget);
                return;
            }
            if (!string.IsNullOrEmpty(current.next)) Show(current.next);
        }

        public void OnChoice(int index)
        {
            if (State != GameState.Choice || overlay != OverlayId.None) return;
            if (current == null || !current.HasChoices || index < 0 || index >= current.choices.Length) return;
            ChoiceData choice = current.choices[index];
            data.SetFlag(choice.flag);
            data.AddLog(Fill(StoryData.InspectorTitle), choice.text);
            dialogue.HideChoices();
            Show(choice.target);
        }

        private void ShowEnding(StoryNode node)
        {
            bool bad = node.endTitle.ToLowerInvariant().Contains("malo");
            State = GameState.Ending;
            overlay = OverlayId.None;
            folder.Toggle(false);
            audioDirector.PlayTrack(bad ? "suspenso" : "revelacion");
            SaveSystem.RevealSeen = true;
            screens.PaintDetective(true);
            RefreshScreens();
            screens.ShowEnding(node.endTitle, node.endText, bad);
        }

        // ------------------------------------------------------------------ ranuras, historial, salida
        private void OpenSlots(bool saving)
        {
            savingMode = saving;
            screens.RenderSlots(SaveSystem.ReadSlots(), saving);
            Open(OverlayId.Slots);
        }

        public void OnSlot(int index)
        {
            if (overlay != OverlayId.Slots || index < 0 || index >= SaveSystem.SlotCount) return;
            if (savingMode)
            {
                SaveSystem.WriteSlot(index, data);
                hud.Flash("Partida guardada · Ranura " + (index + 1));
                screens.RenderSlots(SaveSystem.ReadSlots(), true);
                RefreshTitle();
                return;
            }
            SaveData slot = SaveSystem.ReadSlots()[index];
            if (slot == null) return;
            data = slot.Clone();
            EnterGame();
        }

        private void OpenLog()
        {
            Open(OverlayId.Log);
            screens.RenderLog(data.log);
        }

        private void Quit()
        {
            Open(OverlayId.Bye);
            StartCoroutine(QuitRoutine());
        }

        private IEnumerator QuitRoutine()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            Application.Quit();   // en el Editor no hace nada: queda la pantalla de despedida
        }

        // ------------------------------------------------------------------ opciones
        private void OpenOptions()
        {
            Open(OverlayId.Options);
            PaintOptions();
        }

        private void PaintOptions()
        {
            screens.PaintOptions(brightness, narratorSwatch, dialogue.SpeedIndex, audioDirector, musicPaused);
        }

        public void OnBrightness(float value)
        {
            brightness = value;
            screens.brightnessOverlay.SetBrightness(value / 100f);
        }

        public void OnNarratorColor(int index)
        {
            narratorSwatch = Mathf.Clamp(index, 0, NoirTheme.NarratorSwatches.Length - 1);
            dialogue.SetNarratorColor(NoirTheme.Hex(NoirTheme.NarratorSwatches[narratorSwatch]));
            PaintOptions();
        }

        public void OnSpeed(int index)
        {
            SaveSystem.TextSpeed = index;
            dialogue.SpeedIndex = SaveSystem.TextSpeed;
            PaintOptions();
        }

        public void OnMusicVolume(float value)
        {
            audioDirector.MusicVolume = value / 100f;
            audioDirector.MusicMuted = false;
            PaintOptions();
        }

        public void OnTypeVolume(float value)
        {
            audioDirector.TypeVolume = value / 100f;
            audioDirector.TypeMuted = false;
            PaintOptions();
        }

        public void ToggleMusicPause()
        {
            musicPaused = !musicPaused;
            audioDirector.SetPaused(musicPaused);
            PaintOptions();
        }

        public void ToggleMusicMute()
        {
            audioDirector.MusicMuted = !audioDirector.MusicMuted;
            PaintOptions();
        }

        public void ToggleTypeMute()
        {
            audioDirector.TypeMuted = !audioDirector.TypeMuted;
            audioDirector.TestClick();
            PaintOptions();
        }

        public void TestTypeSound()
        {
            audioDirector.TestClick();
        }
    }
}
