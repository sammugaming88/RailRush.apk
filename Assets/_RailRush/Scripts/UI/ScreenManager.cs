using UnityEngine;
using UnityEngine.UI;
using RailRush.CameraSystem;
using RailRush.Controls;
using RailRush.Core;
using RailRush.Player;
using RailRush.World;

namespace RailRush.UI
{
    /// <summary>
    /// The whole front end: main menu, character select, settings, pause and game
    /// over, plus the tap routing that decides whether a tap hits a button or the
    /// background. Screens are built once at startup and toggled, so opening a menu
    /// during a run allocates nothing.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class ScreenManager : MonoBehaviour
    {
        public enum UiScreen
        {
            None = 0,
            MainMenu = 1,
            Characters = 2,
            Settings = 3,
            Pause = 4,
            GameOver = 5
        }

        GameManager game;
        PlayerController player;
        TrackGenerator track;
        SwipeInput input;
        HudController hud;
        CameraRig cameraRig;
        PlayerRig rig;

        Canvas canvas;
        UiScreen current = UiScreen.None;

        GameObject mainMenuRoot;
        GameObject charactersRoot;
        GameObject settingsRoot;
        GameObject pauseRoot;
        GameObject gameOverRoot;

        Text menuCoinsText;
        Text menuBestText;
        Text[] missionTitles = new Text[MissionSystem.SlotCount];
        Image[] missionFills = new Image[MissionSystem.SlotCount];
        Text[] missionProgress = new Text[MissionSystem.SlotCount];

        Text characterCoinsText;
        readonly UiButton[] characterButtons = new UiButton[5];
        readonly Text[] characterNames = new Text[5];
        readonly Text[] characterTags = new Text[5];
        readonly Image[] characterSwatches = new Image[5];

        UiButton sfxButton;
        UiButton musicButton;
        UiButton qualityButton;
        UiButton resetButton;
        bool resetArmed;

        Text resultScore;
        Text resultBest;
        Text resultCoins;
        Text resultDistance;
        Text resultMissions;

        RunResult lastResult;
        float gameOverDelay;

        public void Initialize(GameManager gameManager, PlayerController playerController, TrackGenerator trackGenerator,
                               SwipeInput swipeInput, HudController hudController, CameraRig rig2)
        {
            game = gameManager;
            player = playerController;
            track = trackGenerator;
            input = swipeInput;
            hud = hudController;
            cameraRig = rig2;
            rig = playerController != null ? playerController.GetComponent<PlayerRig>() : null;

            canvas = UiTheme.CreateCanvas("UI", 100);
            canvas.transform.SetParent(transform, false);

            BuildMainMenu();
            BuildCharacters();
            BuildSettings();
            BuildPause();
            BuildGameOver();

            game.StateChanged += OnStateChanged;
            game.CoinsChanged += OnCoinsChanged;
            game.RunEnded += OnRunEnded;

            Show(UiScreen.MainMenu);
            if (game.State != GameState.Menu) game.ReturnToMenu();
        }

        void OnDestroy()
        {
            if (game == null) return;
            game.StateChanged -= OnStateChanged;
            game.CoinsChanged -= OnCoinsChanged;
            game.RunEnded -= OnRunEnded;
        }

        // ------------------------------------------------------------------
        // Main menu
        // ------------------------------------------------------------------

        void BuildMainMenu()
        {
            mainMenuRoot = PanelRoot("MainMenu", new Color(0.04f, 0.06f, 0.1f, 0.82f));

            UiTheme.Label(mainMenuRoot.transform, "Title", "RAIL RUSH", 148, UiTheme.Text,
                Center, Center, new Vector2(0f, 320f), new Vector2(1400f, 180f));

            UiTheme.Label(mainMenuRoot.transform, "Subtitle", "ENDLESS  SUBWAY  RUNNER", 36, UiTheme.Accent,
                Center, Center, new Vector2(0f, 220f), new Vector2(1200f, 60f));

            UiTheme.Button(mainMenuRoot.transform, "PlayButton", "PLAY", Center, new Vector2(0f, 40f),
                new Vector2(560f, 130f), UiTheme.Accent, BeginRun, 54);

            UiTheme.Button(mainMenuRoot.transform, "CharactersButton", "CHARACTERS", Center, new Vector2(0f, -110f),
                new Vector2(560f, 108f), UiTheme.PanelSoft, () => Show(UiScreen.Characters), 40);

            UiTheme.Button(mainMenuRoot.transform, "SettingsButton", "SETTINGS", Center, new Vector2(0f, -235f),
                new Vector2(560f, 108f), UiTheme.PanelSoft, () => Show(UiScreen.Settings), 40);

            menuBestText = UiTheme.Label(mainMenuRoot.transform, "Best", "BEST 0", 34, UiTheme.Muted,
                TopLeft, TopLeft, new Vector2(60f, -50f), new Vector2(600f, 50f), TextAnchor.UpperLeft);

            menuCoinsText = UiTheme.Label(mainMenuRoot.transform, "Coins", "0", 44, UiTheme.Gold,
                TopRight, TopRight, new Vector2(-64f, -46f), new Vector2(420f, 60f), TextAnchor.UpperRight);

            UiTheme.Box(mainMenuRoot.transform, "CoinDot", UiTheme.Gold, TopRight, TopRight,
                new Vector2(-372f, -60f), new Vector2(28f, 28f));

            RectTransform missionPanel = UiTheme.Rect(mainMenuRoot.transform, "Missions");
            missionPanel.anchorMin = new Vector2(0.5f, 0f);
            missionPanel.anchorMax = new Vector2(0.5f, 0f);
            missionPanel.pivot = new Vector2(0.5f, 0f);
            missionPanel.anchoredPosition = new Vector2(0f, 40f);
            missionPanel.sizeDelta = new Vector2(1000f, 210f);

            UiTheme.Box(missionPanel, "PanelBg", new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), Vector2.zero, new Vector2(1000f, 210f));

            UiTheme.Label(missionPanel, "MissionHeader", "MISSIONS", 28, UiTheme.Accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -14f), new Vector2(400f, 36f), TextAnchor.UpperLeft);

            for (int i = 0; i < MissionSystem.SlotCount; i++)
            {
                float y = -56f - i * 48f;

                missionTitles[i] = UiTheme.Label(missionPanel, "Mission" + i, string.Empty, 26, UiTheme.Text,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, y), new Vector2(640f, 34f), TextAnchor.UpperLeft);

                missionProgress[i] = UiTheme.Label(missionPanel, "MissionProgress" + i, string.Empty, 24, UiTheme.Muted,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, y), new Vector2(280f, 34f), TextAnchor.UpperRight);

                Image background = UiTheme.Box(missionPanel, "MissionBar" + i, new Color(1f, 1f, 1f, 0.14f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, y - 26f), new Vector2(944f, 6f));

                missionFills[i] = UiTheme.Box(background.transform, "Fill", UiTheme.Good, new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f), Vector2.zero, new Vector2(944f, 6f));
            }

            UiTheme.Label(mainMenuRoot.transform, "Version", "v" + BuildInfo.Version, 20, new Color(1f, 1f, 1f, 0.35f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 24f), new Vector2(200f, 30f), TextAnchor.LowerRight);
        }

        // ------------------------------------------------------------------
        // Character select
        // ------------------------------------------------------------------

        void BuildCharacters()
        {
            charactersRoot = PanelRoot("Characters", new Color(0.04f, 0.06f, 0.1f, 0.93f));

            UiTheme.Label(charactersRoot.transform, "Title", "CHARACTERS", 78, UiTheme.Text,
                Center, Center, new Vector2(0f, 380f), new Vector2(1200f, 100f));

            characterCoinsText = UiTheme.Label(charactersRoot.transform, "Coins", "0", 44, UiTheme.Gold,
                TopRight, TopRight, new Vector2(-64f, -46f), new Vector2(420f, 60f), TextAnchor.UpperRight);

            int count = CharacterCatalog.Count;
            for (int i = 0; i < count && i < characterButtons.Length; i++)
            {
                int index = i;
                float x = (i - (count - 1) * 0.5f) * 336f;

                RectTransform card = UiTheme.Rect(charactersRoot.transform, "Card" + i);
                card.anchorMin = Center;
                card.anchorMax = Center;
                card.pivot = Center;
                card.anchoredPosition = new Vector2(x, 10f);
                card.sizeDelta = new Vector2(304f, 470f);

                UiTheme.Box(card, "CardBg", UiTheme.Card, Center, Center, Vector2.zero, new Vector2(304f, 470f));

                characterSwatches[i] = UiTheme.Box(card, "Swatch", UiTheme.Accent, Center, Center,
                    new Vector2(0f, 148f), new Vector2(232f, 96f));

                UiTheme.Box(card, "SwatchTrim", new Color(0f, 0f, 0f, 0.25f), Center, Center,
                    new Vector2(0f, 104f), new Vector2(232f, 12f));

                characterNames[i] = UiTheme.Label(card, "Name", string.Empty, 36, UiTheme.Text,
                    Center, Center, new Vector2(0f, 40f), new Vector2(280f, 50f));

                characterTags[i] = UiTheme.Label(card, "Tagline", string.Empty, 22, UiTheme.Muted,
                    Center, Center, new Vector2(0f, 0f), new Vector2(280f, 34f));

                characterButtons[i] = UiTheme.Button(card, "Select", string.Empty, Center, new Vector2(0f, -150f),
                    new Vector2(240f, 72f), UiTheme.Accent, () => OnCharacterClicked(index), 30);
            }

            UiTheme.Button(charactersRoot.transform, "Back", "BACK", Center, new Vector2(0f, -400f),
                new Vector2(320f, 90f), UiTheme.PanelSoft, () => Show(UiScreen.MainMenu), 34);
        }

        void OnCharacterClicked(int index)
        {
            CharacterDefinition definition = CharacterCatalog.Get(index);
            bool unlocked = game.Save.unlockedCharacters[index];

            if (!unlocked)
            {
                if (game.Coins < definition.unlockCost)
                {
                    if (hud != null) hud.ShowToast("Need " + definition.unlockCost + " coins");
                    return;
                }

                game.Save.coins -= definition.unlockCost;
                game.Save.unlockedCharacters[index] = true;
                game.Save.selectedCharacter = index;
                game.SaveProfile();
                if (game.Audio != null) game.Audio.PlayUnlock();
                if (hud != null) hud.ShowToast(definition.displayName + " unlocked");
            }
            else
            {
                game.Save.selectedCharacter = index;
                game.SaveProfile();
            }

            if (rig != null) PlayerRigBuilder.ApplyCharacter(rig, definition);
            RefreshCharacters();
            OnCoinsChanged(game.Coins);
        }

        // ------------------------------------------------------------------
        // Settings
        // ------------------------------------------------------------------

        void BuildSettings()
        {
            settingsRoot = PanelRoot("Settings", new Color(0.04f, 0.06f, 0.1f, 0.93f));

            UiTheme.Label(settingsRoot.transform, "Title", "SETTINGS", 78, UiTheme.Text,
                Center, Center, new Vector2(0f, 380f), new Vector2(1200f, 100f));

            sfxButton = SettingsRow(0, "SOUND EFFECTS", ToggleSfx);
            musicButton = SettingsRow(1, "MUSIC", ToggleMusic);
            qualityButton = SettingsRow(2, "GRAPHICS", ToggleQuality);
            resetButton = SettingsRow(3, "RESET PROGRESS", ResetProgress);

            UiTheme.Button(settingsRoot.transform, "Back", "BACK", Center, new Vector2(0f, -400f),
                new Vector2(320f, 90f), UiTheme.PanelSoft, () => Show(UiScreen.MainMenu), 34);
        }

        UiButton SettingsRow(int index, string label, System.Action onClick)
        {
            float y = 200f - index * 110f;

            UiTheme.Label(settingsRoot.transform, "Label" + index, label, 34, UiTheme.Text,
                Center, Center, new Vector2(-230f, y), new Vector2(560f, 60f), TextAnchor.MiddleRight);

            return UiTheme.Button(settingsRoot.transform, "Value" + index, string.Empty, Center,
                new Vector2(300f, y), new Vector2(280f, 76f), UiTheme.PanelSoft, onClick, 30);
        }

        void ToggleSfx()
        {
            game.Save.sfxEnabled = !game.Save.sfxEnabled;
            game.SaveProfile();
            game.ApplySettings();
            RefreshSettings();
        }

        void ToggleMusic()
        {
            game.Save.musicEnabled = !game.Save.musicEnabled;
            game.SaveProfile();
            game.ApplySettings();
            RefreshSettings();
        }

        void ToggleQuality()
        {
            game.Save.highQuality = !game.Save.highQuality;
            game.SaveProfile();
            game.ApplySettings();
            RefreshSettings();
        }

        void ResetProgress()
        {
            if (!resetArmed)
            {
                resetArmed = true;
                RefreshSettings();
                return;
            }

            resetArmed = false;
            game.ResetProfile();
            if (rig != null) PlayerRigBuilder.ApplyCharacter(rig, CharacterCatalog.Get(0));
            RefreshSettings();
            RefreshCharacters();
            RefreshHeader();
            if (hud != null) hud.ShowToast("Progress reset");
        }

        // ------------------------------------------------------------------
        // Pause and game over
        // ------------------------------------------------------------------

        void BuildPause()
        {
            pauseRoot = PanelRoot("Pause", new Color(0.03f, 0.05f, 0.09f, 0.86f));

            UiTheme.Label(pauseRoot.transform, "Title", "PAUSED", 96, UiTheme.Text,
                Center, Center, new Vector2(0f, 230f), new Vector2(1200f, 120f));

            UiTheme.Button(pauseRoot.transform, "Resume", "RESUME", Center, new Vector2(0f, 60f),
                new Vector2(520f, 116f), UiTheme.Accent, ResumeRun, 44);

            UiTheme.Button(pauseRoot.transform, "Restart", "RESTART", Center, new Vector2(0f, -70f),
                new Vector2(520f, 104f), UiTheme.PanelSoft, BeginRun, 38);

            UiTheme.Button(pauseRoot.transform, "Quit", "MAIN MENU", Center, new Vector2(0f, -200f),
                new Vector2(520f, 104f), UiTheme.PanelSoft, GoToMenu, 38);
        }

        void BuildGameOver()
        {
            gameOverRoot = PanelRoot("GameOver", new Color(0.04f, 0.05f, 0.08f, 0.88f));

            UiTheme.Label(gameOverRoot.transform, "Title", "RUN OVER", 92, UiTheme.Danger,
                Center, Center, new Vector2(0f, 330f), new Vector2(1200f, 120f));

            resultScore = UiTheme.Label(gameOverRoot.transform, "Score", "0", 120, UiTheme.Text,
                Center, Center, new Vector2(0f, 190f), new Vector2(1200f, 150f));

            resultBest = UiTheme.Label(gameOverRoot.transform, "Best", "BEST 0", 34, UiTheme.Gold,
                Center, Center, new Vector2(0f, 100f), new Vector2(1200f, 50f));

            resultDistance = UiTheme.Label(gameOverRoot.transform, "Distance", "0 m", 34, UiTheme.Muted,
                Center, Center, new Vector2(0f, 54f), new Vector2(1200f, 50f));

            resultCoins = UiTheme.Label(gameOverRoot.transform, "Coins", "+0", 34, UiTheme.Gold,
                Center, Center, new Vector2(0f, 10f), new Vector2(1200f, 50f));

            resultMissions = UiTheme.Label(gameOverRoot.transform, "MissionReward", string.Empty, 30, UiTheme.Good,
                Center, Center, new Vector2(0f, -36f), new Vector2(1200f, 50f));

            UiTheme.Button(gameOverRoot.transform, "Retry", "RETRY", Center, new Vector2(0f, -150f),
                new Vector2(520f, 120f), UiTheme.Accent, BeginRun, 46);

            UiTheme.Button(gameOverRoot.transform, "Menu", "MAIN MENU", Center, new Vector2(0f, -285f),
                new Vector2(520f, 100f), UiTheme.PanelSoft, GoToMenu, 36);
        }

        // ------------------------------------------------------------------
        // Flow
        // ------------------------------------------------------------------

        void BeginRun()
        {
            game.RefreshMissions();
            if (player != null) player.ResetToStart();
            if (track != null) track.ResetTrack();
            if (cameraRig != null) cameraRig.Snap();
            if (input != null) input.Clear();
            if (hud != null) hud.SetVisible(true);
            Show(UiScreen.None);
            game.StartRun();
        }

        void ResumeRun()
        {
            if (game.State == GameState.Paused) game.ResumeRun();
            Show(UiScreen.None);
            if (hud != null) hud.SetVisible(true);
        }

        void GoToMenu()
        {
            Time.timeScale = 1f;
            game.ReturnToMenu();
            if (track != null) track.ResetTrack();
            if (player != null) player.ResetToStart();
            if (cameraRig != null) cameraRig.Snap();
            Show(UiScreen.MainMenu);
        }

        void OnRunEnded(RunResult result)
        {
            lastResult = result;
            gameOverDelay = 1.15f;
            if (hud != null) hud.SetVisible(false);
        }

        void OnStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Running:
                    if (hud != null) hud.SetVisible(true);
                    Show(UiScreen.None);
                    break;
                case GameState.Paused:
                    Show(UiScreen.Pause);
                    break;
                case GameState.Menu:
                    Show(UiScreen.MainMenu);
                    break;
            }
        }

        void OnCoinsChanged(int coins)
        {
            RefreshHeader();
        }

        // ------------------------------------------------------------------
        // Refresh
        // ------------------------------------------------------------------

        void RefreshHeader()
        {
            if (menuCoinsText != null) menuCoinsText.text = game.Coins.ToString();
            if (menuBestText != null) menuBestText.text = "BEST " + game.Save.highScore;
            if (characterCoinsText != null) characterCoinsText.text = game.Coins.ToString();
        }

        void RefreshMissions()
        {
            if (game.Missions == null) return;

            for (int i = 0; i < missionTitles.Length; i++)
            {
                if (i >= game.Missions.Slots.Count) continue;
                MissionSlot slot = game.Missions.Slots[i];

                if (missionTitles[i] != null) missionTitles[i].text = slot.Definition.title;
                if (missionProgress[i] != null)
                {
                    missionProgress[i].text = slot.Progress + " / " + slot.Definition.target + "   +" + slot.Definition.reward;
                }
                if (missionFills[i] != null)
                {
                    Vector2 size = missionFills[i].rectTransform.sizeDelta;
                    size.x = 944f * slot.Fraction;
                    missionFills[i].rectTransform.sizeDelta = size;
                }
            }
        }

        void RefreshCharacters()
        {
            for (int i = 0; i < characterButtons.Length; i++)
            {
                if (i >= CharacterCatalog.Count) continue;

                CharacterDefinition definition = CharacterCatalog.Get(i);
                bool unlocked = game.Save.unlockedCharacters[i];
                bool selected = game.Save.selectedCharacter == i;

                if (characterNames[i] != null) characterNames[i].text = definition.displayName;
                if (characterTags[i] != null) characterTags[i].text = definition.tagline;
                if (characterSwatches[i] != null) characterSwatches[i].color = definition.shirtColor;

                UiButton button = characterButtons[i];
                if (button == null) continue;

                if (selected)
                {
                    button.SetLabel("SELECTED");
                    button.SetColor(UiTheme.Good);
                    button.SetInteractable(true);
                }
                else if (unlocked)
                {
                    button.SetLabel("SELECT");
                    button.SetColor(UiTheme.PanelSoft);
                    button.SetInteractable(true);
                }
                else
                {
                    button.SetLabel(definition.unlockCost.ToString());
                    button.SetColor(game.Coins >= definition.unlockCost ? UiTheme.Gold : new Color(0.35f, 0.38f, 0.45f));
                    button.SetInteractable(true);
                }
            }
        }

        void RefreshSettings()
        {
            if (sfxButton != null) sfxButton.SetLabel(game.Save.sfxEnabled ? "ON" : "OFF");
            if (musicButton != null) musicButton.SetLabel(game.Save.musicEnabled ? "ON" : "OFF");
            if (qualityButton != null) qualityButton.SetLabel(game.Save.highQuality ? "HIGH" : "LOW");

            if (resetButton != null)
            {
                resetButton.SetLabel(resetArmed ? "CONFIRM?" : "RESET");
                resetButton.SetColor(resetArmed ? UiTheme.Danger : UiTheme.PanelSoft);
            }
        }

        void RefreshGameOver()
        {
            if (resultScore != null) resultScore.text = lastResult.score.ToString();
            if (resultBest != null) resultBest.text = lastResult.newBest ? "NEW BEST!" : "BEST " + game.Save.highScore;
            if (resultDistance != null) resultDistance.text = lastResult.distance + " m run";
            if (resultCoins != null) resultCoins.text = "+" + lastResult.coins + " coins";
            if (resultMissions != null)
            {
                resultMissions.text = lastResult.missionReward > 0 ? "+" + lastResult.missionReward + " mission bonus" : string.Empty;
            }
        }

        // ------------------------------------------------------------------
        // Screen switching and input
        // ------------------------------------------------------------------

        void Show(UiScreen screen)
        {
            current = screen;

            if (mainMenuRoot != null) mainMenuRoot.SetActive(screen == UiScreen.MainMenu);
            if (charactersRoot != null) charactersRoot.SetActive(screen == UiScreen.Characters);
            if (settingsRoot != null) settingsRoot.SetActive(screen == UiScreen.Settings);
            if (pauseRoot != null) pauseRoot.SetActive(screen == UiScreen.Pause);
            if (gameOverRoot != null) gameOverRoot.SetActive(screen == UiScreen.GameOver);

            switch (screen)
            {
                case UiScreen.MainMenu:
                    RefreshHeader();
                    RefreshMissions();
                    break;
                case UiScreen.Characters:
                    RefreshCharacters();
                    RefreshHeader();
                    break;
                case UiScreen.Settings:
                    resetArmed = false;
                    RefreshSettings();
                    break;
                case UiScreen.GameOver:
                    RefreshGameOver();
                    break;
            }
        }

        void Update()
        {
            if (game == null) return;

            if (input == null) return;

            if (input.ConsumeBack()) HandleBack();

            Vector2 tap;
            if (input.ConsumeTap(out tap))
            {
                if (UiButton.TryClick(tap))
                {
                    if (game.Audio != null) game.Audio.PlayButton();
                    return;
                }
                HandleBackgroundTap();
            }

            if (game.State == GameState.GameOver)
            {
                gameOverDelay -= Time.unscaledDeltaTime;
                if (gameOverDelay <= 0f && current != UiScreen.GameOver) Show(UiScreen.GameOver);
            }

            if (current == UiScreen.MainMenu) RefreshMissions();
        }

        void HandleBackgroundTap()
        {
            if (current == UiScreen.MainMenu && game.State == GameState.Menu) BeginRun();
            else if (current == UiScreen.GameOver && gameOverDelay <= 0f) BeginRun();
        }

        void HandleBack()
        {
            switch (current)
            {
                case UiScreen.Characters:
                case UiScreen.Settings:
                    Show(UiScreen.MainMenu);
                    break;
                case UiScreen.Pause:
                    ResumeRun();
                    break;
                case UiScreen.GameOver:
                    GoToMenu();
                    break;
                case UiScreen.MainMenu:
                    Application.Quit();
                    break;
                default:
                    if (game.State == GameState.Running) game.PauseRun();
                    break;
            }
        }

        static Vector2 Center { get { return new Vector2(0.5f, 0.5f); } }
        static Vector2 TopLeft { get { return new Vector2(0f, 1f); } }
        static Vector2 TopRight { get { return new Vector2(1f, 1f); } }

        GameObject PanelRoot(string name, Color color)
        {
            Image image = UiTheme.FullScreen(canvas.transform, name, color);
            image.gameObject.SetActive(false);
            return image.gameObject;
        }
    }
}
