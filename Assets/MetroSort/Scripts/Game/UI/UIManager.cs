using System;
using System.Collections;
using System.Collections.Generic;
using MetroSort.Analytics;
using MetroSort.Boosters;
using MetroSort.Economy;
using MetroSort.Levels;
using MetroSort.Persistence;
using MetroSort.Purchases;
using MetroSort.Puzzle;
using MetroSort.Utilities;
using UnityEngine;
using UnityEngine.UI;

namespace MetroSort.Game
{
    /// <summary>
    /// Builds and drives every screen: main menu, gameplay HUD, settings/pause, level complete, level failed,
    /// shop and level select. Portrait-first, reference resolution 1080x1920, laid out inside the safe area.
    /// It only reads game state and forwards button presses; it contains no puzzle rules.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        private static readonly string[] BoosterNames = { "Undo", "Hint", "+Platform", "Shuffle" };
        private static readonly string[] BoosterIcons = { "undo", "hint", "platform", "shuffle" };
        private static readonly Color[] BoosterColors =
        {
            new Color(0.22f, 0.62f, 0.95f), new Color(0.96f, 0.62f, 0.20f), new Color(0.30f, 0.78f, 0.47f), new Color(0.62f, 0.42f, 0.86f)
        };

        private GameApp _app;
        private RectTransform _canvasRect, _root, _labelLayer, _pointer;
        private GameObject _menuBackdrop, _menu, _hud, _settings, _win, _lose, _shop, _levels, _tutorialBanner;
        private Text _menuCoins, _menuLevel, _hudCoins, _hudTitle, _hudProgress, _tutorialText, _toastText;
        private Text _winCoins, _loseTitle, _loseReason, _shopCoins;
        private Button _dailyButton, _winAdButton, _loseContinue, _loseAd, _loseHome, _removeAdsButton;
        private Text _loseLeft, _losePrice;
        // Coin pack buy buttons by product id: their labels follow the store's own prices (StoreCatalog.PricesChanged).
        private readonly Dictionary<string, Button> _priceButtons = new Dictionary<string, Button>();
        private GameObject _losePriceCoin;
        private RectTransform _loseRetry, _loseOffers, _loseActions;
        private GameObject _loseLifeTag, _loseLifeNote;
        private Image _losePanel;
        // Pause card (separate from settings): level, progress, resume / restart / menu and quick sound toggles.
        private GameObject _pause;
        private Text _pauseLevel, _pauseProgress;
        private Button _pauseMusic, _pauseSound;
        private float _musicBeforeMute = 0.6f, _soundBeforeMute = 0.9f;
        private Button _resumeButton, _restartButton, _quitButton, _restoreButton, _privacyButton;
        private GameObject _linksRow, _languages;
        private readonly Button[] _boosterButtons = new Button[4];
        private readonly Text[] _boosterBadges = new Text[4];
        private readonly Text[] _boosterPrices = new Text[4];
        private readonly Image[] _boosterBadgeDots = new Image[4];
        private readonly GameObject[] _boosterPriceRows = new GameObject[4];
        private readonly CanvasGroup[] _boosterGroups = new CanvasGroup[4];
        private static readonly Color BadgeRed = new Color(0.90f, 0.16f, 0.20f);
        private static readonly Color BadgeGreen = new Color(0.28f, 0.74f, 0.20f);

        /// <summary>The booster's picture: the painted set (Art/booster_*, MetroSort-Media/HUD-Gorsel-Promptlari.md) when present.</summary>
        private static string BoosterIcon(int i)
        {
            string painted = "booster_" + BoosterIcons[i];
            return UiKit.Art(painted) != null ? painted : BoosterIcons[i];
        }
        private readonly Button[] _shopBoosterButtons = new Button[4];
        private readonly Text[] _shopBoosterCounts = new Text[4];
        private GameObject _settingsGameRow;
        private RectTransform _hudFill, _hudTrack;
        private float _hudFillTarget = 40f;
        // The boarded count on the HUD trails the puzzle: it goes up when the riders of a departing train land on
        // the bar (CollectBoarded), so the number and the action on the platform tell the same story.
        private int _boardedShown = -1, _boardedTarget, _collecting;
        private float _boardedChanged;
        private BoardState _progressState;
        private object _progressBoard;
        private Text _menuLives, _menuLivesTimer, _noLivesTimer, _noLivesCount;
        private GameObject _noLives;
        private Button _refillButton, _livesAdButton, _livesPlayButton, _livesUnlimitedButton;
        private Image[] _lifePips;
        private Image _menuInfinity, _noLivesInfinity;
        private int _livesShown = -1;
        private Coroutine _livesFill;
        private readonly Image[] _winStars = new Image[3];
        private readonly FlipBook[] _winStarSpins = new FlipBook[3];
        // Star chest row on the win card (see ProgressionManager.CompleteLevel).
        private RectTransform _chestIcon;
        private Text _chestPrize;
        private ChestIdle _chestIdle;
        private Image _winChip;
        private Button _winHome, _playButton;
        private static readonly Color HardRed = new Color(0.90f, 0.22f, 0.24f);
        private static readonly Color SuperPurple = new Color(0.58f, 0.32f, 0.88f);
        private FlipBook _winCoinSpin;
        private readonly List<Text> _labels = new List<Text>();
        private CanvasGroup _toastGroup;
        private RectTransform _levelsGrid;
        private Text _levelsPageLabel, _levelsBannerName;
        private ScrollRect _levelsScroll;
        private Button _levelsPlay;
        private Button _levelsPrev, _levelsNext;
        private int _levelsPage;
        private const int LevelsPerPage = Chapters.Size;
        private float _toastUntil, _secretTime;
        private int _secretTaps;
        private bool _pointerOn, _settingsInGame;
        private Vector3 _pointerWorld;

        // ------------------------------------------------------------------ construction

        public void Init(GameApp app)
        {
            _app = app;
            Canvas canvas = UiKit.CreateCanvas(transform);
            _canvasRect = (RectTransform)canvas.transform;
            // Catches taps and drags on the station; sits behind every other UI element.
            Image catcher = UiKit.MakeImage(canvas.transform, "InputCatcher", null, new Color(0f, 0f, 0f, 0f), true);
            UiKit.Stretch(catcher.rectTransform);
            catcher.gameObject.AddComponent<InputCatcher>().App = app;
            _labelLayer = UiKit.Stretch(UiKit.MakeRect("WorldLabels", canvas.transform));
            _root = UiKit.Stretch(UiKit.MakeRect("SafeArea", canvas.transform));
            _root.gameObject.AddComponent<SafeArea>();

            BuildHud();
            BuildMenu();
            BuildPointer(canvas.transform);
            BuildSettings();
            BuildLanguages();
            BuildPause();
            BuildShop();
            BuildLevels();
            BuildWin();
            BuildLose();
            BuildMoreGames();
            BuildNoLives();
            BuildStarterOffer();
            BuildToast();

            GameServices s = app.Services;
            app.States.Changed += OnStateChanged;
            StoreCatalog.PricesChanged += Refresh;
            s.Economy.Changed += Refresh;
            s.Boosters.Changed += Refresh;
            s.Lives.Changed += RefreshLives;
            s.Store.Changed += Refresh;
            s.Achievements.Unlocked += OnAchievement;
            app.Game.BoardChanged += Refresh;
            app.Game.LevelWon += ShowWin;
            app.Game.LevelLost += ShowLose;
            app.Game.Message += Toast;
            OnStateChanged(app.States.Current);
        }

        private void OnAchievement(AchievementDefinition def)
        {
            _app.Audio.Play(Sfx.Achievement);
            Toast(Loc.F("Achievement: {0}  +{1} coins", Loc.T(def.Title), def.Reward));
        }

        /// <summary>Detaches from game events; call before destroying this UI (for example to rebuild it in another language).</summary>
        public void Unsubscribe()
        {
            GameServices s = _app.Services;
            _app.States.Changed -= OnStateChanged;
            StoreCatalog.PricesChanged -= Refresh;
            s.Economy.Changed -= Refresh;
            s.Boosters.Changed -= Refresh;
            s.Store.Changed -= Refresh;
            s.Achievements.Unlocked -= OnAchievement;
            _app.Game.BoardChanged -= Refresh;
            _app.Game.LevelWon -= ShowWin;
            _app.Game.LevelLost -= ShowLose;
            _app.Game.Message -= Toast;
            if (_app.MoreGames != null) _app.MoreGames.Changed -= RefreshMoreGames;
        }

        private Button Btn(Transform parent, string label, Color color, Action onClick, float w, float h, int font = 46)
        {
            return UiKit.MakeButton(parent, label, color, () => { _app.Audio.Play(Sfx.Click); onClick(); }, w, h, font);
        }

        /// <summary>The coin counter: a dark glassy pill with a big coin on its left and a green plus that opens the shop.</summary>
        private Text CoinPill(Transform parent, float ax, float ay, float x, float y)
        {
            RectTransform holder = UiKit.Place(UiKit.MakeRect("Coins", parent), ax, ay, x, y, 300f, 100f);
            Image pill = UiKit.MakeImage(holder, "Pill", UiPremium.Pill, new Color(0.10f, 0.20f, 0.45f, 0.92f));
            UiKit.Place(pill.rectTransform, 0.5f, 0.5f, 10f, 0f, 260f, 76f);
            Image coin = UiKit.AddIcon(holder, "coin", 104f, 0f, 0.5f, 40f, 2f);
            coin.gameObject.AddComponent<Bob>().Height = 3f;
            Text text = UiKit.MakeText(holder, "0", 46, Color.white, TextAnchor.MiddleCenter);
            UiKit.Stretch(text.rectTransform, 86f, 8f, 66f, 4f);
            // Never wrap a number onto two lines; shrink it instead.
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 24;
            text.resizeTextMaxSize = 46;
            UiKit.Emboss(text, new Color(0.03f, 0.08f, 0.22f, 0.95f));
            Button plus = UiPremium.MakeRoundButton(holder, UiPremium.Round, UiPremium.Green, () => { _app.Audio.Play(Sfx.Click); OpenShop(); }, 70f);
            UiKit.Place((RectTransform)plus.transform, 1f, 0.5f, -6f, 0f, 70f, 70f);
            Text p = UiKit.MakeText(plus.transform, "+", 58, Color.white);
            UiKit.Stretch(p.rectTransform, 0f, 6f, 0f, 0f);
            UiKit.Emboss(p, new Color(0.08f, 0.32f, 0.06f, 0.95f));
            return text;
        }

        private void BuildMenu()
        {
            RectTransform menu = UiKit.Stretch(UiKit.MakeRect("Menu", _root));
            _menu = menu.gameObject;

            // Key art fills the whole screen (not just the safe area) behind the menu, cropped to cover.
            Sprite keyArt = UiKit.Art("keyart");
            if (keyArt != null)
            {
                Image backdrop = UiKit.MakeImage(_root.parent, "MenuBackdrop", keyArt, Color.white);
                UiKit.Stretch(backdrop.rectTransform);
                var cover = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                cover.aspectRatio = keyArt.rect.width / keyArt.rect.height;
                backdrop.transform.SetSiblingIndex(_root.GetSiblingIndex());
                _menuBackdrop = backdrop.gameObject;
            }

            Sprite logo = UiKit.Art("logo");
            Image plate;
            if (logo != null)
            {
                plate = UiKit.MakeImage(menu, "TitlePlate", logo, Color.white);
                plate.preserveAspect = true;
                UiKit.Place(plate.rectTransform, 0.5f, 1f, 0f, -150f, 800f, 800f * logo.rect.height / logo.rect.width);
                plate.gameObject.AddComponent<Bob>();
            }
            else
            {
                plate = UiKit.MakeImage(menu, "TitlePlate", UiKit.ButtonSprite, Palette.UiPrimary);
                plate.pixelsPerUnitMultiplier = 0.6f;
                UiKit.Place(plate.rectTransform, 0.5f, 1f, 0f, -190f, 880f, 300f);
                Text title = UiKit.MakeText(plate.transform, Application.productName.ToUpperInvariant(), 116, Color.white);
                UiKit.Stretch(title.rectTransform, 20f, 104f, 20f, 16f);
                UiKit.Emboss(title, new Color(0.06f, 0.20f, 0.46f, 0.95f));
                title.GetComponent<Outline>().effectDistance = new Vector2(4f, -4f);
                Image strip = UiKit.MakeImage(plate.transform, "LineStrip", UiKit.Rounded, Color.white);
                UiKit.Place(strip.rectTransform, 0.5f, 0f, 0f, 44f, 520f, 76f);
                for (int i = 0; i < Palette.Lines.Length; i++)
                {
                    Image dot = UiKit.MakeImage(plate.transform, "Line" + i, UiKit.Circle, Palette.Lines[i]);
                    UiKit.Place(dot.rectTransform, 0.5f, 0f, (i - 2.5f) * 76f, 82f, 46f, 46f);
                    dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                }
            }
            // Tester shortcut: seven quick taps on the title unlock every level. Remove before a public release.
            plate.raycastTarget = true;
            var secret = plate.gameObject.AddComponent<Button>();
            secret.transition = Selectable.Transition.None;
            secret.onClick.AddListener(() =>
            {
                if (Time.unscaledTime - _secretTime > 1.5f) _secretTaps = 0;
                _secretTime = Time.unscaledTime;
                if (++_secretTaps < 7) return;
                _secretTaps = 0;
                _app.Services.Save.Data.HighestUnlocked = 9999;
                _app.Services.Save.Save();
                _app.Audio.Play(Sfx.Achievement);
                Refresh();
                Toast("All levels unlocked for testing");
            });

            // Settings: the painted round button with its gold rim, the white gear lifted by a soft shadow.
            Button settings = UiPremium.MakeRoundButton(menu, UiPremium.Round, UiPremium.Blue, () => { _app.Audio.Play(Sfx.Click); OpenSettings(false); }, 108f);
            settings.name = "Button_Settings";
            UiKit.Place((RectTransform)settings.transform, 0f, 1f, 34f, -36f, 108f, 108f);
            ArtRound(settings);
            Image gear = UiKit.AddIcon(settings.transform, "gear", 70f, 0.5f, 0.5f, 0f, 4f);
            var gearShadow = gear.gameObject.AddComponent<Shadow>();
            gearShadow.effectColor = new Color(0.02f, 0.08f, 0.30f, 0.6f);
            gearShadow.effectDistance = new Vector2(0f, -3f);
            _menuCoins = CoinPill(menu, 1f, 1f, -30f, -40f);
            BuildLivesPill(menu);

            // The next level on the navy plaque with the gold rim, as on the other screens.
            Sprite plaque = UiKit.Art("lose_info_plate");
            Image levelPill = UiKit.MakeImage(menu, "LevelPill", plaque != null ? plaque : UiKit.Card, Color.white);
            levelPill.preserveAspect = plaque != null;
            if (plaque == null) levelPill.pixelsPerUnitMultiplier = 1.5f;
            UiKit.Place(levelPill.rectTransform, 0.5f, 0f, 0f, 540f, 760f, plaque != null ? 110f : 84f);
            _menuLevel = UiPremium.Heading(levelPill.transform, "", 38, Color.white, new Color(0.02f, 0.05f, 0.18f, 0.95f));
            UiKit.Stretch(_menuLevel.rectTransform, 60f, 6f, 60f, 4f);
            UiKit.OneLine(_menuLevel, 38, 22);

            Button play = Btn(menu, "PLAY", Palette.UiGreen, OnPlay, 640f, 170f, 88);
            UiKit.Place((RectTransform)play.transform, 0.5f, 0f, 0f, 340f, 640f, 170f);
            ArtButton(play, "btn_green");
            play.GetComponent<PressScale>().Breathe = 0.03f;
            _playButton = play;

            // The bottom bar: one navy, gold-rimmed panel with four slots, a big icon and a short label in each.
            // Three slots: Play opens the level map, so the map needs no slot of its own.
            Sprite barArt = UiKit.Art("menu_bar3");
            const float BarW = 800f;
            float barH = barArt != null ? BarW * barArt.rect.height / barArt.rect.width : 190f;
            Image bar = UiKit.MakeImage(menu, "MenuBar", barArt != null ? barArt : UiKit.Rounded, barArt != null ? Color.white : new Color(0.06f, 0.14f, 0.40f));
            bar.preserveAspect = barArt != null;
            UiKit.Place(bar.rectTransform, 0.5f, 0f, 0f, 24f, BarW, barH);
            float[] slotX = { 0.21f, 0.5f, 0.79f };
            Button shop = MenuSlot(bar.rectTransform, slotX[0], barH, "menu_icon_shop", "shop", "Shop", OpenShop);
            _dailyButton = MenuSlot(bar.rectTransform, slotX[1], barH, "menu_icon_gift", "gift", "Daily Gift", OnDaily);
            _dailyBadge = UiKit.MakeImage(_dailyButton.transform, "Badge", UiKit.Circle, BadgeRed);
            UiKit.Place(_dailyBadge.rectTransform, 1f, 1f, -22f, -14f, 50f, 50f);
            Text bang = UiPremium.Heading(_dailyBadge.transform, "!", 34, Color.white, new Color(0.35f, 0.02f, 0.04f, 0.95f));
            UiKit.Stretch(bang.rectTransform, 0f, 3f, 0f, 0f);
            // The studio's other games, in the last slot, shown once there is a game to offer; the games themselves
            // appear only in the panel it opens.
            _moreGamesButton = MenuSlot(bar.rectTransform, slotX[2], barH, "menu_icon_games", "play", "Our Games", OpenMoreGames);
            _moreGamesButton.gameObject.SetActive(false);
        }

        /// <summary>One slot of the menu bar: a pressable area over the slot with its icon and a short label.</summary>
        private Button MenuSlot(RectTransform bar, float fx, float barH, string art, string fallback, string label, UnityEngine.Events.UnityAction onClick)
        {
            Image hit = UiKit.MakeImage(bar, "Slot_" + label, null, new Color(1f, 1f, 1f, 0f), true);
            UiKit.Place(hit.rectTransform, 0f, 0.5f, bar.sizeDelta.x * fx, 0f, 220f, barH * 0.92f);
            hit.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Button b = hit.gameObject.AddComponent<Button>();
            b.targetGraphic = hit;
            b.onClick.AddListener(() => { _app.Audio.Play(Sfx.Click); onClick(); });
            hit.gameObject.AddComponent<PressScale>();
            Image icon = UiKit.AddIcon(hit.transform, UiKit.Art(art) != null ? art : fallback, barH * 0.66f, 0.5f, 0.5f, 0f, barH * 0.13f);
            icon.raycastTarget = false;
            Text t = UiPremium.Heading(hit.transform, label, 30, Color.white, new Color(0.02f, 0.06f, 0.20f, 0.95f));
            UiKit.Place(t.rectTransform, 0.5f, 0f, 0f, barH * 0.06f, 210f, 44f);
            UiKit.OneLine(t, 30, 18);
            return b;
        }

        /// <summary>
        /// Behind the HUD, over the station: a soft vignette that darkens the corners and draws the eye to the
        /// middle, and a few faint sunbeams slanting in from the top left that sway very slowly.
        /// </summary>
        private void BuildAtmosphere(RectTransform hud)
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Vignette" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 0.55f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.2f, r));
                    px[y * N + x] = new Color32(10, 14, 40, (byte)(255f * 0.62f * a));
                }
            tex.SetPixels32(px);
            tex.Apply();
            var vignette = UiKit.MakeRect("Vignette", hud).gameObject.AddComponent<RawImage>();
            vignette.texture = tex;
            vignette.raycastTarget = false;
            UiKit.Stretch(vignette.rectTransform, -60f, -60f, -60f, -60f);

            // Sunbeams: long soft bars, brighter in the middle of their width, fading along their length.
            var beam = new Texture2D(16, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Beam" };
            var bp = new Color32[16 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 16; x++)
                {
                    float across = 1f - Mathf.Abs((x + 0.5f) / 16f * 2f - 1f);
                    float along = Mathf.Clamp01((y + 0.5f) / 64f);
                    bp[y * 16 + x] = new Color32(255, 246, 220, (byte)(255f * across * across * along * along));
                }
            beam.SetPixels32(bp);
            beam.Apply();
            float[] xs = { -380f, -170f, 60f };
            float[] widths = { 150f, 90f, 120f };
            for (int i = 0; i < xs.Length; i++)
            {
                var ray = UiKit.MakeRect("Sunbeam", hud).gameObject.AddComponent<RawImage>();
                ray.texture = beam;
                ray.raycastTarget = false;
                ray.color = new Color(1f, 1f, 1f, 0.17f);
                RectTransform rt = UiKit.Place(ray.rectTransform, 0.5f, 1f, xs[i], 40f, widths[i], 1500f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.localRotation = Quaternion.Euler(0f, 0f, 28f);
                var sway = ray.gameObject.AddComponent<Sway2D>();
                sway.Phase = i * 1.7f;
            }
        }

        private void BuildHud()
        {
            RectTransform hud = UiKit.Stretch(UiKit.MakeRect("Hud", _root));
            _hud = hud.gameObject;
            BuildAtmosphere(hud);

            // Top bar: the same gold-rimmed navy board as the timetable below it.
            RectTransform bar = UiKit.Place(UiKit.MakeRect("TopBar", hud), 0.5f, 1f, 0f, -26f, 1024f, 158f);
            Image barRim = UiKit.MakeImage(bar, "Rim", UiPremium.Pill, new Color(1f, 0.74f, 0.20f));
            UiKit.Stretch(barRim.rectTransform);
            barRim.pixelsPerUnitMultiplier = 0.7f;
            var barShadow = barRim.gameObject.AddComponent<Shadow>();
            barShadow.effectColor = new Color(0f, 0.02f, 0.10f, 0.45f);
            barShadow.effectDistance = new Vector2(0f, -8f);
            Image barBoard = UiKit.MakeImage(bar, "Board", UiPremium.Pill, new Color(0.10f, 0.17f, 0.38f, 0.97f));
            UiKit.Stretch(barBoard.rectTransform, 7f, 7f, 7f, 7f);
            barBoard.pixelsPerUnitMultiplier = 0.7f;
            Button pause = UiPremium.MakeRoundButton(bar, UiPremium.Round, UiPremium.Blue, () => { _app.Audio.Play(Sfx.Click); OnPause(); }, 118f);
            pause.name = "Button_Pause";
            UiKit.Place((RectTransform)pause.transform, 0f, 0.5f, 22f, 2f, 118f, 118f);
            UiKit.AddIcon(pause.transform, "pause", 74f, 0.5f, 0.5f, 0f, 3f);
            _hudTitle = UiPremium.Heading(bar, "", 48, Color.white, new Color(0.03f, 0.06f, 0.20f, 0.95f));
            UiKit.Place(_hudTitle.rectTransform, 0.5f, 1f, -40f, -10f, 520f, 66f);
            // Boarding progress: a gold bar filling as passengers board, the count written on it.
            RectTransform track = UiKit.Place(UiKit.MakeRect("Progress", bar), 0.5f, 0f, -40f, 22f, 480f, 46f);
            _hudTrack = track;
            Image trackBack = UiKit.MakeImage(track, "Track", UiPremium.Pill, new Color(0.03f, 0.06f, 0.16f, 0.95f));
            UiKit.Stretch(trackBack.rectTransform);
            Image fill = UiKit.MakeImage(track, "Fill", UiPremium.Pill, new Color(0.40f, 0.86f, 0.30f));
            _hudFill = UiKit.Place(fill.rectTransform, 0f, 0.5f, 4f, 0f, 40f, 38f);
            // A glassy highlight along the top of the fill, and a darker band along its foot, for a rounded tube.
            Image shine = UiKit.MakeImage(fill.transform, "Shine", UiPremium.Pill, new Color(1f, 1f, 1f, 0.32f));
            RectTransform shineRect = shine.rectTransform;
            shineRect.anchorMin = new Vector2(0f, 0.52f);
            shineRect.anchorMax = new Vector2(1f, 1f);
            shineRect.offsetMin = new Vector2(9f, 0f);
            shineRect.offsetMax = new Vector2(-9f, -5f);
            Image foot = UiKit.MakeImage(fill.transform, "Foot", UiPremium.Pill, new Color(0.05f, 0.35f, 0.08f, 0.35f));
            RectTransform footRect = foot.rectTransform;
            footRect.anchorMin = new Vector2(0f, 0f);
            footRect.anchorMax = new Vector2(1f, 0.32f);
            footRect.offsetMin = new Vector2(6f, 2f);
            footRect.offsetMax = new Vector2(-6f, 0f);
            // Who is counted: a passenger badge at the left end of the bar.
            Image riderDisc = UiKit.MakeImage(track, "RiderBadge", UiPremium.Round, UiPremium.Blue);
            RectTransform riderRect = UiKit.Place(riderDisc.rectTransform, 0f, 0.5f, -30f, 2f, 66f, 66f);
            riderRect.pivot = new Vector2(0.5f, 0.5f);
            Image rider = UiKit.MakeImage(riderDisc.transform, "Rider", UiPremium.Rider, Color.white);
            UiKit.Stretch(rider.rectTransform, 12f, 14f, 12f, 10f);
            rider.preserveAspect = true;
            _hudProgress = UiPremium.Heading(track, "", 30, Color.white, new Color(0.03f, 0.06f, 0.20f, 0.95f));
            UiKit.Stretch(_hudProgress.rectTransform, 10f, 4f, 10f, 2f);
            _hudProgress.resizeTextForBestFit = true;
            _hudProgress.resizeTextMinSize = 16;
            _hudProgress.resizeTextMaxSize = 30;
            _hudCoins = CoinPill(bar, 1f, 0.5f, -20f, 0f);
            // No shop shortcut during a level: the plus would only crowd the counter on the bar.
            Transform hudPlus = _hudCoins.transform.parent.Find("RoundButton");
            if (hudPlus != null) hudPlus.gameObject.SetActive(false);
            // A smaller counter than the menu's, kept well inside the bar: the pill used to keep its menu size and
            // run out over the bar's gold rim on the right.
            var coinHolder = (RectTransform)_hudCoins.transform.parent;
            UiKit.Place(coinHolder, 1f, 0.5f, -36f, 0f, 230f, 86f);
            Transform coinPill = coinHolder.Find("Pill");
            if (coinPill != null) UiKit.Place((RectTransform)coinPill, 0.5f, 0.5f, 14f, 0f, 196f, 66f);
            UiKit.Stretch(_hudCoins.rectTransform, 86f, 8f, 20f, 4f);
            BuildScheduleBar(hud);

            // Boosters: four chunky buttons on a gold-rimmed navy tray that matches the top bar. Each big icon pokes
            // out over its button's top edge; a red badge in the corner counts the charges, and once they run out a
            // green plus and the coin price show instead. A booster that can't be used now dims, keeping its colour.
            RectTransform tray = UiKit.Place(UiKit.MakeRect("BoosterTray", hud), 0.5f, 0f, 0f, 14f, 1044f, 206f);
            Image trayRim = UiKit.MakeImage(tray, "Rim", UiPremium.Pill, new Color(1f, 0.74f, 0.20f));
            UiKit.Stretch(trayRim.rectTransform);
            trayRim.pixelsPerUnitMultiplier = 0.75f;
            var trayShadow = trayRim.gameObject.AddComponent<Shadow>();
            trayShadow.effectColor = new Color(0f, 0.02f, 0.10f, 0.45f);
            trayShadow.effectDistance = new Vector2(0f, -8f);
            Image trayBoard = UiKit.MakeImage(tray, "Board", UiPremium.Pill, new Color(0.10f, 0.17f, 0.38f, 0.97f));
            UiKit.Stretch(trayBoard.rectTransform, 7f, 7f, 7f, 7f);
            trayBoard.pixelsPerUnitMultiplier = 0.75f;
            Action[] actions = { () => _app.Game.UseUndo(), () => _app.Game.UseHint(), () => _app.Game.UseExtraPlatform(), () => _app.Game.UseShuffle() };
            for (int i = 0; i < 4; i++)
            {
                Action action = actions[i];
                // No tile behind the booster: the painted icon stands straight on the tray. The touch area is an
                // invisible box the size of the slot, and the whole booster sinks a little when pressed.
                Image hit = UiKit.MakeImage(tray, "Button_" + BoosterNames[i], null, new Color(0f, 0f, 0f, 0f), true);
                UiKit.Place(hit.rectTransform, 0.5f, 0f, (i - 1.5f) * 250f, 18f, 230f, 174f);
                // Booster buttons play their own success/failure sounds, so no generic click here.
                var b = hit.gameObject.AddComponent<Button>();
                b.targetGraphic = hit;
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => action());
                hit.gameObject.AddComponent<PressScale>();
                _boosterGroups[i] = hit.gameObject.AddComponent<CanvasGroup>();
                Image icon = UiKit.AddIcon(b.transform, BoosterIcon(i), 168f, 0.5f, 0.5f, 0f, 14f);
                var iconShadow = icon.gameObject.AddComponent<Shadow>();
                iconShadow.effectColor = new Color(0f, 0f, 0.08f, 0.35f);
                iconShadow.effectDistance = new Vector2(0f, -6f);

                // Price row along the bottom, shown only when no charges are left.
                RectTransform price = UiKit.Place(UiKit.MakeRect("Price", b.transform), 0.5f, 0f, 0f, 12f, 150f, 46f);
                Image pricePill = UiKit.MakeImage(price, "Pill", UiPremium.Pill, new Color(0.03f, 0.06f, 0.18f, 0.6f));
                UiKit.Stretch(pricePill.rectTransform);
                UiKit.AddIcon(price, "coin", 42f, 0f, 0.5f, 26f, 0f);
                _boosterPrices[i] = UiPremium.Heading(price, "", 30, new Color(1f, 0.93f, 0.55f), new Color(0.22f, 0.10f, 0f, 0.9f));
                UiKit.Stretch(_boosterPrices[i].rectTransform, 50f, 2f, 12f, 0f);
                _boosterPriceRows[i] = price.gameObject;

                // Badge on a white ring at the icon's top-right shoulder: the count, or a plus.
                Image ring = UiKit.MakeImage(b.transform, "BadgeRing", UiKit.Circle, Color.white);
                UiKit.Place(ring.rectTransform, 0.5f, 0.5f, 74f, 62f, 68f, 68f);
                var ringShadow = ring.gameObject.AddComponent<Shadow>();
                ringShadow.effectColor = new Color(0f, 0f, 0.08f, 0.35f);
                ringShadow.effectDistance = new Vector2(0f, -4f);
                Image dot = UiKit.MakeImage(ring.transform, "Badge", UiKit.Circle, BadgeRed);
                UiKit.Stretch(dot.rectTransform, 6f, 6f, 6f, 6f);
                _boosterBadgeDots[i] = dot;
                _boosterBadges[i] = UiPremium.Heading(dot.transform, "", 34, Color.white, new Color(0.35f, 0.02f, 0.04f, 0.95f));
                UiKit.Stretch(_boosterBadges[i].rectTransform, 0f, 3f, 0f, 0f);
                _boosterButtons[i] = b;
            }

            Image banner = UiKit.MakeImage(hud, "Tutorial", UiKit.Card, Color.white);
            UiKit.Place(banner.rectTransform, 0.5f, 0f, 0f, 250f, 990f, 116f);
            _tutorialText = UiKit.MakeText(banner.transform, "", 38, Palette.UiInk);
            Sprite guide = UiKit.Art("conductor_point");
            if (guide != null)
            {
                Image img = UiKit.MakeImage(banner.transform, "Conductor", guide, Color.white);
                img.preserveAspect = true;
                UiKit.Place(img.rectTransform, 0f, 0f, 6f, 8f, 180f, 180f);
            }
            UiKit.Stretch(_tutorialText.rectTransform, guide != null ? 190f : 26f, 8f, 26f, 8f);
            _tutorialText.resizeTextForBestFit = true;
            _tutorialText.resizeTextMinSize = 22;
            _tutorialText.resizeTextMaxSize = 38;
            _tutorialBanner = banner.gameObject;
            _tutorialBanner.SetActive(false);
        }

        private NextTrainsStrip _nextTrains;

        private void BuildScheduleBar(RectTransform hud)
        {
            _nextTrains = NextTrainsStrip.Make(hud);
        }

        private void RefreshSchedule(BoardState state)
        {
            if (_nextTrains != null) _nextTrains.Show(state);
        }

        // Where the fingertip is in Art/icon_tap.png (256 px, measured): the hand is pivoted on it.
        private static readonly Vector2 FingerTip = new Vector2(80f / 256f, 1f - 73f / 256f);
        private const float HandTilt = 20f;
        private RectTransform _pointerHand, _pointerRipple;
        private Image _pointerRippleImage;

        /// <summary>
        /// The next thing to touch (a tutorial step or a paid hint): a cartoon hand whose fingertip taps it, with a
        /// ring rippling out on every tap. The hand trails down and to the right, so the passenger it points at stays
        /// in view. (It used to be a yellow disc over the passenger's chest, which hid who was meant.)
        /// </summary>
        private void BuildPointer(Transform canvas)
        {
            _pointer = UiKit.Place(UiKit.MakeRect("Pointer", canvas), 0.5f, 0.5f, 0f, 0f, 10f, 10f);
            _pointerRippleImage = UiKit.MakeImage(_pointer, "Ripple", UiPremium.Ring, new Color(1f, 0.93f, 0.45f, 0f));
            _pointerRipple = UiKit.Place(_pointerRippleImage.rectTransform, 0.5f, 0.5f, 0f, 0f, 150f, 150f);
            Sprite art = UiKit.Art("icon_tap");
            Image hand = UiKit.MakeImage(_pointer, "Hand", art != null ? art : UiKit.Circle, art != null ? Color.white : UiPremium.Gold);
            hand.preserveAspect = true;
            _pointerHand = hand.rectTransform;
            _pointerHand.anchorMin = _pointerHand.anchorMax = new Vector2(0.5f, 0.5f);
            _pointerHand.pivot = art != null ? FingerTip : new Vector2(0.5f, 0.5f);
            _pointerHand.sizeDelta = new Vector2(210f, 210f);
            _pointerHand.anchoredPosition = Vector2.zero;
            // Tilted so the arm comes in from the side rather than over the passenger queued behind.
            _pointerHand.localRotation = Quaternion.Euler(0f, 0f, HandTilt);
            var shadow = hand.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.02f, 0.05f, 0.15f, 0.30f);
            shadow.effectDistance = new Vector2(6f, -8f);
            _pointer.gameObject.SetActive(false);
        }

        /// <summary>One tap every 0.9 s: the hand glides in, presses (the ring starts), and lifts away again.</summary>
        private void AnimatePointer()
        {
            if (GameSettings.ReducedMotion)
            {
                _pointerHand.anchoredPosition = Vector2.zero;
                _pointerHand.localScale = Vector3.one;
                _pointerRippleImage.color = new Color(1f, 0.93f, 0.45f, 0.75f);
                _pointerRipple.localScale = Vector3.one * 0.8f;
                return;
            }
            float t = Time.unscaledTime / 0.9f;
            float phase = t - Mathf.Floor(t);
            float press = phase < 0.40f ? Ease.Smooth(phase / 0.40f) : phase < 0.55f ? 1f : 1f - Ease.Smooth((phase - 0.55f) / 0.45f);
            // Back along the arm (down and to the side, following the tilt) when lifted.
            Vector2 arm = Quaternion.Euler(0f, 0f, HandTilt) * new Vector2(1f, -1f).normalized;
            _pointerHand.anchoredPosition = arm * 48f * (1f - press);
            _pointerHand.localScale = Vector3.one * (1f - 0.08f * press);
            float ripple = phase >= 0.42f ? (phase - 0.42f) / 0.58f : -1f;
            _pointerRippleImage.color = new Color(1f, 0.93f, 0.45f, ripple < 0f ? 0f : 0.95f * (1f - ripple));
            _pointerRipple.localScale = Vector3.one * (ripple < 0f ? 0.3f : 0.3f + 0.9f * ripple);
        }

        /// <summary>Puts artwork at the left end of a wide row button and moves its label over.</summary>
        private static void RowIcon(Button row, string icon)
        {
            if (UiKit.Icon(icon) == null) return;
            float h = ((RectTransform)row.transform).sizeDelta.y;
            UiKit.AddIcon(row.transform, icon, h * 0.86f, 0f, 0.5f, 62f, 5f);
            UiKit.Stretch(UiKit.LabelOf(row).rectTransform, 112f, Mathf.Min(16f, h * 0.12f), 14f, 6f);
        }

        /// <summary>The conductor standing on top of a modal card. Returns null when the artwork is missing.</summary>
        private static Image Mascot(RectTransform card, string pose, float size, float x, float y)
        {
            Sprite sprite = UiKit.Art("conductor_" + pose);
            if (sprite == null) return null;
            Image img = UiKit.MakeImage(card, "Conductor", sprite, Color.white);
            img.preserveAspect = true;
            img.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(size, size);
            img.gameObject.AddComponent<Bob>().Height = 6f;
            return img;
        }

        private bool _hadHint;

        /// <summary>The conductor slides up from the bottom corner for a moment (a hint was found).</summary>
        private void MascotPop(string pose)
        {
            Sprite sprite = UiKit.Art("conductor_" + pose);
            if (sprite == null || GameSettings.ReducedMotion || !isActiveAndEnabled) return;
            _app.Audio.Play(Sfx.MascotPop);
            StartCoroutine(MascotPopRoutine(sprite));
        }

        private IEnumerator MascotPopRoutine(Sprite sprite)
        {
            Image img = UiKit.MakeImage(_root, "ConductorPop", sprite, Color.white);
            img.preserveAspect = true;
            _flying.Add(img.gameObject);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(300f, 300f);
            const float hidden = -320f, shown = 250f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.30f)
            {
                if (img == null) yield break;
                rt.anchoredPosition = new Vector2(12f, Mathf.LerpUnclamped(hidden, shown, Ease.OutBack(t)));
                yield return null;
            }
            for (float t = 0f; t < 1.4f; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                rt.anchoredPosition = new Vector2(12f, shown + Mathf.Sin(t * 6f) * 6f);
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
            {
                if (img == null) yield break;
                rt.anchoredPosition = new Vector2(12f, Mathf.Lerp(shown, hidden, Ease.InCubic(t)));
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        /// <summary>
        /// A reward opens in the middle of the screen: the 3D box (gift_open / chest_open, Tools/art/rewardbox.py)
        /// wobbles, bursts open in a flash of light with rays behind it, the amount pops up, and the coins fly one
        /// by one into the coin counter, which counts up as they land. Falls back to a toast.
        /// </summary>
        private void RevealReward(string prefix, string message, int coins)
        {
            if (GameSettings.ReducedMotion || !HasRewardBox(prefix) || !isActiveAndEnabled)
            {
                _app.Audio.Play(Sfx.Coins);
                Toast(message);
                return;
            }
            StartCoroutine(RevealRoutine(prefix, message, coins));
        }

        // The painted reward box stands with its base here (canvas units from the centre) and is drawn 1.25x its
        // pixel size, about 640 units wide.
        private const float BoxFloor = -140f, BoxScale = 1.25f;

        private static void ShowBoxState(Image art, Sprite state)
        {
            art.sprite = state;
            art.rectTransform.sizeDelta = new Vector2(state.rect.width, state.rect.height) * BoxScale;
        }

        /// <summary>Stars (and, out of a gift, confetti) burst from the box's mouth, fan out, and fall as they fade.</summary>
        private IEnumerator Sparkles(Transform parent, Vector2 at, bool confetti)
        {
            Sprite star = UiKit.Art("star") ?? UiKit.Icon("star");
            Color[] paper = { new Color(1f, 0.82f, 0.22f), new Color(1f, 0.42f, 0.55f), new Color(0.30f, 0.76f, 1f), new Color(0.52f, 0.92f, 0.40f) };
            int count = confetti ? 28 : 18;
            var bits = new List<Image>();
            var velocity = new List<Vector2>();
            var spin = new List<float>();
            for (int i = 0; i < count; i++)
            {
                bool isStar = star != null && (!confetti || i % 3 == 0);
                Image img = isStar
                    ? UiKit.MakeImage(parent, "Sparkle", star, new Color(1f, 0.97f, 0.82f, 1f))
                    : UiKit.MakeImage(parent, "Confetti", UiKit.Rounded, paper[i % paper.Length]);
                img.preserveAspect = isStar;
                float size = isStar ? UnityEngine.Random.Range(36f, 72f) : UnityEngine.Random.Range(14f, 22f);
                UiKit.Place(img.rectTransform, 0.5f, 0.5f, at.x, at.y, size, isStar ? size : size * 1.7f);
                float angle = UnityEngine.Random.Range(25f, 155f) * Mathf.Deg2Rad;
                bits.Add(img);
                velocity.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(700f, 1350f));
                spin.Add(UnityEngine.Random.Range(-540f, 540f));
            }
            const float life = 1.2f;
            for (float t = 0f; t < life; t += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < bits.Count; i++)
                {
                    Image img = bits[i];
                    if (img == null) continue; // the reveal was closed early
                    velocity[i] = velocity[i] * Mathf.Exp(-2.4f * dt) + new Vector2(0f, -1500f * dt);
                    RectTransform rt = img.rectTransform;
                    rt.anchoredPosition += velocity[i] * dt;
                    rt.localRotation = Quaternion.Euler(0f, 0f, rt.localEulerAngles.z + spin[i] * dt);
                    Color c = img.color;
                    c.a = 1f - Mathf.Clamp01((t - 0.5f) / (life - 0.5f));
                    img.color = c;
                }
                yield return null;
            }
            foreach (Image img in bits)
                if (img != null) Destroy(img.gameObject);
        }

        /// <summary>True when a reward box can be shown opening: its painted states or the older flip-book.</summary>
        private static bool HasRewardBox(string prefix)
        {
            return (UiKit.Art(prefix + "_0") != null && UiKit.Art(prefix + "_2") != null) || UiKit.Art(prefix + "_open") != null;
        }

        // While a reward counts up, the coin counters show this instead of the balance (-1: show the balance).
        private int _coinDisplay = -1;

        private Text VisibleCoinCounter()
        {
            if (_win != null && _win.activeSelf) return _winBank;
            if (_shop != null && _shop.activeSelf) return _shopCoins;
            if (_menu != null && _menu.activeSelf) return _menuCoins;
            return _hudCoins;
        }

        private IEnumerator RevealRoutine(string prefix, string message, int coins)
        {
            int balance = _app.Services.Economy.Coins;
            _coinDisplay = Mathf.Max(0, balance - coins);
            Refresh();

            Image dim = UiKit.MakeImage(_root, "RewardReveal", null, new Color(0.03f, 0.05f, 0.14f, 0f), true);
            UiKit.Stretch(dim.rectTransform, -40f, -40f, -40f, -40f);
            _flying.Add(dim.gameObject);
            Sprite raysArt = UiKit.Art("rays");
            Image rays = null;
            if (raysArt != null)
            {
                rays = UiKit.MakeImage(dim.transform, "Rays", raysArt, new Color(1f, 0.92f, 0.6f, 0f));
                rays.preserveAspect = true;
                UiKit.Place(rays.rectTransform, 0.5f, 0.5f, 0f, 160f, 1100f, 1100f);
                rays.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rays.gameObject.AddComponent<Spin>().DegreesPerSecond = 18f;
            }
            // The box: the three painted states (Art/<prefix>_0 shut, _1 bursting open, _2 open and full, cut from
            // MetroSort-Media/Gorseller/<prefix>-states.png) when they are there, else the older rendered flip-book.
            Sprite shut = UiKit.Art(prefix + "_0"), bursting = UiKit.Art(prefix + "_1"), full = UiKit.Art(prefix + "_2");
            bool painted = shut != null && bursting != null && full != null;
            FlipBook box = null;
            RectTransform b, boxRoot = null;
            Image boxArt = null;
            if (painted)
            {
                // Standing on a soft shadow and scaled from its base, so the swaps between states stay planted.
                boxRoot = UiKit.Place(UiKit.MakeRect("Box", dim.transform), 0.5f, 0.5f, 0f, BoxFloor, 10f, 10f);
                Image shadow = UiKit.MakeImage(boxRoot, "Shadow", UiKit.Circle, new Color(0f, 0f, 0.06f, 0.38f));
                UiKit.Place(shadow.rectTransform, 0.5f, 0.5f, 0f, 8f, 540f, 70f);
                boxArt = UiKit.MakeImage(boxRoot, "Art", shut, Color.white);
                RectTransform art = boxArt.rectTransform;
                art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
                art.pivot = new Vector2(0.5f, 0f);
                art.anchoredPosition = Vector2.zero;
                ShowBoxState(boxArt, shut);
                // The coins leave from the open box's mouth.
                b = UiKit.Place(UiKit.MakeRect("Mouth", dim.transform), 0.5f, 0.5f, 0f, BoxFloor + 300f, 10f, 10f);
            }
            else
            {
                box = UiKit.MakeFlipBook(dim.transform, prefix + "_open", 700f);
                b = (RectTransform)box.transform;
                b.anchoredPosition = new Vector2(0f, 160f);
            }
            Text amount = UiPremium.Heading(dim.transform, "+" + Loc.Number(coins), 120, UiPremium.Gold, new Color(0.45f, 0.20f, 0.0f, 1f));
            UiKit.Place(amount.rectTransform, 0.5f, 0.5f, 0f, -250f, 800f, 150f);
            amount.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            amount.color = new Color(1f, 1f, 1f, 0f);
            Text label = UiKit.MakeText(dim.transform, message, 48, new Color(1f, 1f, 1f, 0f));
            UiKit.Place(label.rectTransform, 0.5f, 0.5f, 0f, -370f, 960f, 90f);
            UiKit.Emboss(label, new Color(0.02f, 0.05f, 0.16f, 0.9f));
            Image guide = null;
            Sprite onlooker = UiKit.Art("conductor_surprised");
            if (onlooker != null)
            {
                guide = UiKit.MakeImage(dim.transform, "Conductor", onlooker, new Color(1f, 1f, 1f, 0f));
                guide.preserveAspect = true;
                UiKit.Place(guide.rectTransform, 0.5f, 0.5f, 330f, -40f, 300f, 300f);
            }
            Image flash = UiKit.MakeImage(dim.transform, "Flash", null, new Color(1f, 0.98f, 0.9f, 0f));
            UiKit.Stretch(flash.rectTransform);

            _app.Audio.Play(Sfx.ChestOpen);
            float t0 = Time.unscaledTime;
            if (painted)
            {
                // Drop onto its shadow, then rattle harder and harder while light starts to leak out.
                const float land = 0.35f, rattle = 0.7f;
                while (Time.unscaledTime - t0 < land + rattle)
                {
                    if (dim == null) yield break;
                    float t = Time.unscaledTime - t0;
                    dim.color = new Color(0.03f, 0.05f, 0.14f, Mathf.Min(1f, t * 5f) * 0.86f);
                    if (t < land)
                    {
                        float k = t / land;
                        boxRoot.anchoredPosition = new Vector2(0f, BoxFloor + 220f * (1f - Ease.OutCubic(k)));
                        boxRoot.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, Ease.OutBack(k));
                    }
                    else
                    {
                        float k = (t - land) / rattle, wave = Mathf.Sin(k * Mathf.PI * 14f);
                        boxRoot.anchoredPosition = new Vector2(wave * 6f * k, BoxFloor);
                        boxRoot.localRotation = Quaternion.Euler(0f, 0f, wave * (2f + 8f * k));
                        float squash = 0.05f * k * Mathf.Sin(k * Mathf.PI * 14f + 1.3f);
                        boxRoot.localScale = new Vector3(1f + squash, 1f - squash, 1f);
                        if (rays != null) rays.color = new Color(1f, 0.92f, 0.6f, 0.4f * k);
                    }
                    yield return null;
                }
                boxRoot.anchoredPosition = new Vector2(0f, BoxFloor);
                boxRoot.localRotation = Quaternion.identity;
                ShowBoxState(boxArt, bursting);
                StartCoroutine(Sparkles(dim.transform, b.anchoredPosition, prefix == "gift"));
            }
            else
            {
                // Drop in, then the box rattles and bursts (the burst is frame 10 of 24 in the sheet).
                const float play = 1.5f, burstAt = play * 10f / 24f;
                box.PlayOnce(play);
                while (Time.unscaledTime - t0 < burstAt)
                {
                    if (dim == null) yield break;
                    float t = Time.unscaledTime - t0;
                    dim.color = new Color(0.03f, 0.05f, 0.14f, Mathf.Min(1f, t * 5f) * 0.86f);
                    b.localScale = Vector3.one * Ease.OutBack(Mathf.Min(1f, t / 0.3f));
                    yield return null;
                }
            }

            // Burst: flash, rays, the amount, the conductor. The painted box springs open, squashed by the blast,
            // then stretching up and settling, as the bursting state gives way to the open, overflowing one.
            _app.Audio.Play(Sfx.Coins);
            Haptics.Success();
            if (guide != null) guide.sprite = UiKit.Art("conductor_cheer") ?? guide.sprite;
            const float burst = 0.7f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / burst)
            {
                if (dim == null) yield break;
                float s = t * burst;
                float fade = Mathf.Clamp01(1f - s / 0.3f);
                flash.color = new Color(1f, 0.98f, 0.9f, 0.9f * fade * fade);
                if (rays != null)
                {
                    rays.color = new Color(1f, 0.92f, 0.6f, Mathf.Lerp(painted ? 0.4f : 0f, 0.95f, Mathf.Min(1f, s * 4f)));
                    rays.rectTransform.localScale = Vector3.one * (0.8f + 0.2f * Ease.OutBack(Mathf.Min(1f, s * 3f)));
                }
                amount.color = new Color(1f, 1f, 1f, Mathf.Min(1f, s * 4f));
                amount.rectTransform.localScale = Vector3.one * Ease.OutBack(Mathf.Min(1f, s * 2.4f));
                label.color = new Color(1f, 1f, 1f, Mathf.Min(1f, s * 2f));
                if (guide != null) guide.color = new Color(1f, 1f, 1f, Mathf.Min(1f, s * 3f));
                if (painted)
                {
                    if (s > 0.09f && boxArt.sprite != full) ShowBoxState(boxArt, full);
                    float spring = Mathf.Exp(-6f * s) * Mathf.Cos(s * Mathf.PI * 2f * 2.6f);
                    boxRoot.localScale = new Vector3(1f + 0.12f * spring, 1f - 0.16f * spring, 1f);
                }
                else b.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            if (painted && boxRoot != null) boxRoot.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(0.35f);
            if (dim == null) yield break;

            // The coins fly into the counter one by one and it counts up as they land.
            Text counter = VisibleCoinCounter();
            RectTransform counterPill = counter != null ? (RectTransform)counter.transform.parent : null;
            int flyers = coins > 0 ? Mathf.Clamp(coins / 10, 6, 14) : 0;
            int landed = 0, given = 0;
            Vector2 from = b.anchoredPosition;
            Vector2 to = counter != null ? (Vector2)dim.rectTransform.InverseTransformPoint(counter.transform.parent.position) : from;
            var flying = new List<RectTransform>();
            for (int i = 0; i < flyers; i++)
            {
                Image c = UiKit.AddIcon(dim.transform, "coin", 96f, 0.5f, 0.5f, from.x, from.y);
                flying.Add(c.rectTransform);
            }
            float start = Time.unscaledTime;
            const float flight = 0.6f, stagger = 0.07f;
            while (landed < flyers)
            {
                if (dim == null) { _coinDisplay = -1; Refresh(); yield break; }
                float now = Time.unscaledTime - start;
                // Let the counter show through as the coins head for it.
                dim.color = new Color(0.03f, 0.05f, 0.14f, Mathf.Lerp(0.86f, 0.35f, Mathf.Clamp01(now / 0.4f)));
                for (int i = 0; i < flying.Count; i++)
                {
                    RectTransform c = flying[i];
                    if (c == null) continue;
                    float k = (now - i * stagger) / flight;
                    if (k < 0f) continue;
                    if (k >= 1f)
                    {
                        Destroy(c.gameObject);
                        flying[i] = null;
                        landed++;
                        int share = landed == flyers ? coins - given : coins / flyers;
                        given += share;
                        _coinDisplay += share;
                        if (counter != null) counter.text = Loc.Number(_coinDisplay);
                        if (counterPill != null) counterPill.localScale = Vector3.one * 1.15f;
                        _app.Audio.Play(Sfx.CoinTick);
                        continue;
                    }
                    // A curved path: out to the side and up, then into the counter, shrinking as it goes.
                    float e = k * k * (3f - 2f * k);
                    Vector2 control = from + new Vector2((i % 2 == 0 ? -1f : 1f) * (160f + 30f * (i % 4)), 220f);
                    Vector2 p = Vector2.Lerp(Vector2.Lerp(from, control, e), Vector2.Lerp(control, to, e), e);
                    c.anchoredPosition = p;
                    c.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.6f, e);
                    c.localRotation = Quaternion.Euler(0f, 0f, k * 360f * (i % 2 == 0 ? 1f : -1f));
                }
                if (counterPill != null) counterPill.localScale = Vector3.Lerp(counterPill.localScale, Vector3.one, Time.unscaledDeltaTime * 10f);
                yield return null;
            }
            _coinDisplay = -1;
            Refresh();
            if (counterPill != null) counterPill.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(0.6f);
            if (dim == null) yield break;
            var group = dim.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
            {
                if (dim == null) yield break;
                group.alpha = 1f - t;
                yield return null;
            }
            if (dim != null) Destroy(dim.gameObject);
        }

        private Button Row(RectTransform content, string label, Color color, Action onClick, float height = 112f, int font = 42)
        {
            return Btn(content, label, color, onClick, 780f, height, font);
        }

        private void BuildSettings()
        {
            RectTransform body;
            _settings = UiPremium.Modal(_root, "Settings", "Settings", 940f, 1180f, () => { _app.Audio.Play(Sfx.Click); CloseSettings(); }, out body);
            SaveData data = _app.Services.Save.Data;

            // Language: every language as its own button, the current one in green (no second list to open).
            Text langHead = UiPremium.Heading(body, "Language", 42, Color.white, UiPremium.DeepBlue);
            UiKit.Place(langHead.rectTransform, 0f, 1f, 24f, -6f, 600f, 56f);
            langHead.alignment = TextAnchor.MiddleLeft;
            string[] languages = Loc.Languages;
            const float LangW = 270f, LangH = 86f;
            for (int i = 0; i < languages.Length; i++)
            {
                string language = languages[i];
                bool current = language == Loc.Language;
                int row = i / 3, col = i % 3;
                int inRow = Mathf.Min(3, languages.Length - row * 3);
                float x = (col - (inRow - 1) * 0.5f) * (LangW + 18f);
                Button b = Btn(body, "", current ? UiPremium.Green : UiPremium.Blue, () => PickLanguage(language), LangW, LangH, 34);
                ArtButton(b, current ? "btn_green" : "btn_blue");
                UiKit.Place((RectTransform)b.transform, 0.5f, 1f, x, -76f - row * (LangH + 16f), LangW, LangH);
                // Set after creation: labels made through UiKit are translated, a language's own name must not be.
                UiKit.LabelOf(b).text = Loc.NativeName(language);
                // The country's round flag (Art/flag_<code>, from MetroSort-Media/Gorseller/Bayraklar) before the name.
                Sprite flag = UiKit.Art("flag_" + language);
                if (flag != null)
                {
                    Image f = UiKit.MakeImage(b.transform, "Flag", flag, Color.white);
                    f.preserveAspect = true;
                    UiKit.Place(f.rectTransform, 0f, 0.5f, 12f, 3f, LangH - 18f, LangH - 18f);
                    UiKit.Stretch(UiKit.LabelOf(b).rectTransform, LangH - 2f, 10f, 14f, 6f);
                    UiKit.OneLine(UiKit.LabelOf(b), 32, 18);
                }
            }
            float y = -76f - ((languages.Length + 2) / 3) * (LangH + 16f) - 20f;

            // Big round toggles, as in the studio's other games: sound, music, vibration (Android) and assisted taps.
            var toggles = new List<KeyValuePair<string, Action>>
            {
                new KeyValuePair<string, Action>("Sound", () => { data.SfxVolume = data.SfxVolume > 0.01f ? 0f : 0.9f; _app.Audio.SfxVolume = data.SfxVolume; }),
                new KeyValuePair<string, Action>("Music", () => { data.MusicVolume = data.MusicVolume > 0.01f ? 0f : 0.6f; _app.Audio.MusicVolume = data.MusicVolume; }),
            };
#if UNITY_ANDROID
            toggles.Add(new KeyValuePair<string, Action>("Vibration", () => { data.Vibration = !data.Vibration; if (data.Vibration) Haptics.Tap(); }));
#endif
            toggles.Add(new KeyValuePair<string, Action>("Assisted taps", () => { data.AssistedMode = !data.AssistedMode; }));
            _settingToggles.Clear();
            float step = 872f / toggles.Count;
            for (int i = 0; i < toggles.Count; i++)
            {
                string label = toggles[i].Key;
                Action flip = toggles[i].Value;
                float x = -436f + step * (i + 0.5f);
                Button round = UiPremium.MakeRoundButton(body, UiPremium.Round, UiPremium.Gold, () =>
                {
                    _app.Audio.Play(Sfx.Click);
                    flip();
                    ApplySettings();
                }, 150f);
                UiKit.Place((RectTransform)round.transform, 0.5f, 1f, x, y, 150f, 150f);
                string icon = label == "Sound" ? "icon_sound" : label == "Music" ? "icon_music" : label == "Vibration" ? "icon_vibration" : "icon_tap";
                if (UiKit.Art(icon) == null) icon = label == "Vibration" ? "icon_motion" : icon;
                UiKit.AddIcon(round.transform, icon, 104f, 0.5f, 0.5f, 0f, 4f);
                Text name = UiPremium.Heading(body, label, 34, Color.white, UiPremium.DeepBlue);
                UiKit.Place(name.rectTransform, 0.5f, 1f, x, y - 158f, step - 8f, 46f);
                UiKit.OneLine(name, 34, 20);
                Text state = UiPremium.Heading(body, "", 30, UiPremium.Green, new Color(0.02f, 0.20f, 0.02f, 0.9f));
                UiKit.Place(state.rectTransform, 0.5f, 1f, x, y - 202f, step - 8f, 40f);
                _settingToggles.Add(new SettingToggle { Key = label, Round = round, State = state });
            }
            y -= 270f;

            // In a level the pause card carries resume, restart and leave; this row stays hidden.
            RectTransform game = UiKit.Place(UiKit.MakeRect("GameButtons", body), 0.5f, 1f, 0f, y, 872f, 10f);
            _settingsGameRow = game.gameObject;
            _resumeButton = Btn(game, "Resume", UiPremium.Green, CloseSettings, 600f, 130f, 56);
            _restartButton = Btn(game, "Restart Level", UiPremium.Orange, () => { _settings.SetActive(false); LeaveLevel(RestartChecked); }, 420f, 110f, 40);
            _quitButton = Btn(game, "Back to Menu", UiPremium.Red, () => { _settings.SetActive(false); LeaveLevel(_app.GoToMenu); }, 420f, 110f, 40);

            // On the menu: restore purchases and the privacy policy (or, where the law asks, the ad consent choices).
            _restoreButton = Btn(body, "Restore Purchases", UiPremium.Blue, () => _app.Services.Store.Restore(ok => Toast(ok ? "Purchases restored" : "Nothing to restore")), 620f, 100f, 38);
            UiKit.Place((RectTransform)_restoreButton.transform, 0.5f, 1f, 0f, y - 10f, 620f, 100f);
            RectTransform links = UiKit.Place(UiKit.MakeRect("Links", body), 0.5f, 1f, 0f, y - 126f, 860f, 100f);
            _linksRow = links.gameObject;
            _privacyButton = Btn(links, "Privacy", UiPremium.DeepBlue, OpenPrivacy, 620f, 100f, 38);
            ArtButton(_restoreButton, "btn_blue");
            ArtButton(_privacyButton, "btn_blue");
            UiKit.Place((RectTransform)_privacyButton.transform, 0.5f, 0.5f, 0f, 0f, 620f, 100f);
            _settingsMenuHeight = 118f + 34f - (y - 126f - 100f) + 40f;
            _settingsGameHeight = 118f + 34f - y + 30f;
        }

        private sealed class SettingToggle
        {
            public string Key;
            public Button Round;
            public Text State;
        }

        private readonly List<SettingToggle> _settingToggles = new List<SettingToggle>();
        private float _settingsMenuHeight = 1180f, _settingsGameHeight = 900f;

        /// <summary>The studio's privacy page for the current language; empty when none is configured.</summary>
        private string PrivacyPage
        {
            get
            {
                MonetizationConfig money = _app.Services.Monetization;
                return money != null ? money.PrivacyPolicyFor(Loc.Language) : "";
            }
        }

        /// <summary>
        /// Where the ad consent law applies (EEA, UK), the consent choices can be changed here, as Google requires;
        /// their form links the privacy policy. Everywhere else the button opens the policy page itself.
        /// </summary>
        private void OpenPrivacy()
        {
            var ads = _app.Services.Ads;
            if (ads.PrivacyOptionsRequired)
            {
                ads.ShowPrivacyOptions(error => { if (error != null) Toast("Privacy options are not available right now"); });
                return;
            }
            string page = PrivacyPage;
            if (!string.IsNullOrEmpty(page)) Application.OpenURL(page);
        }

        // ------------------------------------------------------------------ language picker

        /// <summary>
        /// Every language the game speaks, each named in itself (so a player can always find their own); the
        /// current one is green. Picking one saves it and rebuilds the UI in it.
        /// </summary>
        private void BuildLanguages()
        {
            RectTransform body;
            string[] languages = Loc.Languages;
            _languages = UiPremium.Modal(_root, "Languages", "Language", 760f, 190f + languages.Length * 124f, () => { _app.Audio.Play(Sfx.Click); CloseLanguages(); }, out body);
            for (int i = 0; i < languages.Length; i++)
            {
                string language = languages[i];
                bool current = language == Loc.Language;
                Button b = Btn(body, "", current ? UiPremium.Green : UiPremium.Blue, () => PickLanguage(language), 560f, 104f, 44);
                UiKit.Place((RectTransform)b.transform, 0.5f, 1f, 0f, -6f - i * 124f, 560f, 104f);
                // Set after creation: labels made through UiKit are translated, a language's own name must not be.
                UiKit.LabelOf(b).text = Loc.NativeName(language);
            }
        }

        // One card at a time: the taller settings card would show its ribbon above the language list.
        private void OpenLanguages()
        {
            _settings.SetActive(false);
            _languages.SetActive(true);
        }

        private void CloseLanguages()
        {
            _languages.SetActive(false);
            _settings.SetActive(true);
        }

        private void PickLanguage(string language)
        {
            if (language == Loc.Language)
            {
                CloseLanguages();
                return;
            }
            // The UI is rebuilt in the new language and reopens on the settings card.
            _languages.SetActive(false);
            SaveData data = _app.Services.Save.Data;
            data.Language = language;
            _app.Services.Save.Save();
            _app.ChangeLanguage(language);
        }


        // Settings rows: label on the left, behind its icon when the artwork is there.
        private static readonly Dictionary<string, string> SettingIcons = new Dictionary<string, string>
        {
            { "Music", "icon_music" }, { "Sound", "icon_sound" }, { "Assisted taps", "icon_tap" },
            { "Reduced motion", "icon_motion" }, { "Fast trains", "icon_fast" }, { "Language", "icon_language" },
        };

        /// <summary>Adds the row's icon and returns where its label should start.</summary>
        private static float RowIconFor(Transform tile, string label)
        {
            string icon;
            if (!SettingIcons.TryGetValue(label, out icon) || UiKit.Art(icon) == null) return 36f;
            UiKit.AddIcon(tile, icon, 92f, 0f, 0.5f, 72f, 6f);
            return 128f;
        }

        private Slider SliderRow(RectTransform body, string label, float value, Action<float> onChanged, ref float y)
        {
            Image tile = UiPremium.MakeTile(body, label + "Row", 0.5f, 1f, 0f, y, 872f, 118f);
            float left = RowIconFor(tile.transform, label);
            Text text = UiKit.MakeText(tile.transform, label, 42, UiPremium.Ink, TextAnchor.MiddleLeft);
            UiKit.Place(text.rectTransform, 0f, 0.5f, left, 4f, 200f, 90f);
            float width = 872f - left - 200f - 50f;
            Slider slider = UiKit.MakeSlider(tile.transform, value, v => onChanged(v), width);
            UiKit.Place((RectTransform)slider.transform, 1f, 0.5f, -36f, 4f, width, 70f);
            y -= 136f;
            return slider;
        }

        private ToggleSwitch SwitchRow(RectTransform body, string label, Action onClick, ref float y)
        {
            Image tile = UiPremium.MakeTile(body, label + "Row", 0.5f, 1f, 0f, y, 872f, 118f);
            float left = RowIconFor(tile.transform, label);
            Text text = UiKit.MakeText(tile.transform, label, 42, UiPremium.Ink, TextAnchor.MiddleLeft);
            UiKit.Stretch(text.rectTransform, left, 10f, 230f, 4f);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 24;
            text.resizeTextMaxSize = 42;
            ToggleSwitch sw = ToggleSwitch.Make(tile.transform, () => { _app.Audio.Play(Sfx.Click); onClick(); });
            UiKit.Place((RectTransform)sw.transform, 1f, 0.5f, -36f, 4f, 170f, 84f);
            y -= 136f;
            return sw;
        }



        // The shop: the coin balance stays at the top, everything under it scrolls. LayoutShop stacks the starter
        // offer (only while it runs) over the rest: bundles, coin packs, boosters and Remove Ads.
        private const float ShopWidth = 932f;
        private const float StarterSectionHeight = 470f;
        private const float BundleHeight = 236f;
        private static readonly Color StarterBoard = new Color(0.36f, 0.15f, 0.60f);
        private static readonly Color FeaturedBoard = new Color(0.13f, 0.22f, 0.50f);
        private RectTransform _shopContent, _shopStarter, _shopRest;
        private ScrollRect _shopScroll;
        private float _shopRestHeight;
        private Text _shopStarterTimer;

        private void BuildShop()
        {
            RectTransform body;
            _shop = UiPremium.Modal(_root, "Shop", "Shop", 1000f, 1400f, () => { _app.Audio.Play(Sfx.Click); _shop.SetActive(false); }, out body);
            // The card ends above the menu's bottom bar, so its gold frame is seen whole and the list never runs
            // on under the bar.
            ((RectTransform)_shop.transform.Find("Panel")).anchoredPosition = new Vector2(0f, 40f);

            // Coin balance under the ribbon.
            _shopCoins = CoinPill(body, 0.5f, 1f, 0f, 0f);
            Transform plus = _shopCoins.transform.parent.Find("RoundButton");
            if (plus != null) plus.gameObject.SetActive(false);

            // The scrolling list under it; the transparent viewport takes drags that start between the cards.
            Image viewport = UiKit.MakeImage(body, "Viewport", null, new Color(0f, 0f, 0f, 0f), true);
            // It stops inside the gold frame's bottom edge.
            UiKit.Stretch(viewport.rectTransform, 0f, 60f, 0f, 104f);
            viewport.gameObject.AddComponent<RectMask2D>();
            _shopContent = UiKit.MakeRect("Content", viewport.transform);
            _shopContent.anchorMin = new Vector2(0f, 1f);
            _shopContent.anchorMax = new Vector2(1f, 1f);
            _shopContent.pivot = new Vector2(0.5f, 1f);
            _shopContent.anchoredPosition = Vector2.zero;
            _shopContent.sizeDelta = Vector2.zero;
            _shopScroll = viewport.gameObject.AddComponent<ScrollRect>();
            _shopScroll.viewport = viewport.rectTransform;
            _shopScroll.content = _shopContent;
            _shopScroll.horizontal = false;
            _shopScroll.vertical = true;
            _shopScroll.movementType = ScrollRect.MovementType.Elastic;
            _shopScroll.scrollSensitivity = 40f;

            _shopStarter = ShopSection("Starter", StarterSectionHeight);
            ShopStarter(_shopStarter);
            _shopRest = ShopSection("Offers", 0f);
            _shopRestHeight = BuildShopOffers(_shopRest);
            _shopRest.sizeDelta = new Vector2(ShopWidth, _shopRestHeight);
            LayoutShop();
            Mascot((RectTransform)body.parent, "thumbs", 220f, -390f, -14f);
        }

        private RectTransform ShopSection(string name, float height)
        {
            return UiKit.Place(UiKit.MakeRect(name, _shopContent), 0.5f, 1f, 0f, 0f, ShopWidth, height);
        }

        /// <summary>Shows the starter offer while it runs, stacks the rest under it and scrolls back to the top.</summary>
        private void LayoutShop()
        {
            if (_shopContent == null) return;
            bool starter = _app.Services.Store.StarterAvailable(Now());
            _shopStarter.gameObject.SetActive(starter);
            float top = starter ? StarterSectionHeight : 0f;
            _shopRest.anchoredPosition = new Vector2(0f, -top);
            _shopContent.sizeDelta = new Vector2(0f, top + _shopRestHeight);
            _shopScroll.StopMovement();
            _shopContent.anchoredPosition = Vector2.zero;
        }

        /// <summary>Bundles, coin packs, boosters and Remove Ads, top to bottom. Returns the height they take.</summary>
        private float BuildShopOffers(RectTransform rest)
        {
            GameServices s = _app.Services;
            var bundles = new List<StoreProduct>();
            var packs = new List<StoreProduct>();
            StoreProduct removeAds = null;
            foreach (StoreProduct product in StoreCatalog.Products)
            {
                if (product.OncePerPlayer) continue;              // the starter pack has a section of its own
                if (product.IsBundle) bundles.Add(product);
                else if (product.Consumable) packs.Add(product);
                else removeAds = product;
            }
            float y = 0f;

            // Bundles, the biggest first: it sets the scale the others are judged by.
            if (bundles.Count > 0)
            {
                y = ShopHeading(rest, "Bundles", y);
                bundles.Sort((a, b) => b.Coins.CompareTo(a.Coins));
                for (int i = 0; i < bundles.Count; i++)
                {
                    string flag = i == 0 ? "BEST VALUE" : (i == 1 && bundles.Count > 2 ? "MOST POPULAR" : null);
                    y += flag != null ? 46f : 24f;             // flags ride over the card's top edge
                    ShopBundle(rest, bundles[i], y, flag);
                    y += BundleHeight;
                }
                y += 34f;
            }

            // Coin packs: the biggest one featured across the top, the others sharing a row with the free coins.
            packs.Sort((a, b) => b.Coins.CompareTo(a.Coins));
            y = ShopHeading(rest, "Coins", y);
            if (packs.Count > 0)
            {
                y += 46f;
                ShopFeatured(rest, packs[0], packs, y);
                y += 330f;
            }
            int cards = Mathf.Max(1, packs.Count);
            float cardW = (ShopWidth - (cards - 1) * 22f) / cards;
            y += 52f;
            for (int i = 1; i < packs.Count; i++) ShopPack(rest, packs[i], -466f + cardW * 0.5f + (i - 1) * (cardW + 22f), y, cardW);
            ShopFreeCoins(rest, -466f + cardW * 0.5f + (cards - 1) * (cardW + 22f), y, cardW);
            y += 330f + 34f;

            // Boosters: each on a disc of its own colour, with the owned count and a coin price.
            y = ShopHeading(rest, "Boosters", y);
            y += 22f;
            for (int i = 0; i < 4; i++)
            {
                var type = (BoosterType)i;
                float x = -351f + i * 234f;
                Image card = UiPremium.MakeTile(rest, "Booster" + i, 0.5f, 1f, x, -y, 216f, 316f);
                Image disc = UiKit.MakeImage(card.transform, "Disc", UiPremium.Round, BoosterColors[i]);
                UiKit.Place(disc.rectTransform, 0.5f, 1f, 0f, -18f, 140f, 140f);
                UiKit.AddIcon(disc.transform, BoosterIcon(i), 100f, 0.5f, 0.5f, 0f, 4f);
                Text name = UiKit.MakeText(card.transform, BoosterNames[i], 30, UiPremium.Ink);
                UiKit.Place(name.rectTransform, 0.5f, 1f, 0f, -164f, 200f, 44f);
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 18;
                name.resizeTextMaxSize = 30;
                Image badge = UiKit.MakeImage(card.transform, "Count", UiPremium.Round, UiPremium.Red);
                UiKit.Place(badge.rectTransform, 1f, 1f, 14f, 14f, 70f, 70f);
                _shopBoosterCounts[i] = UiKit.MakeText(badge.transform, "", 32, Color.white);
                UiKit.Stretch(_shopBoosterCounts[i].rectTransform, 0f, 4f, 0f, 0f);
                UiKit.Emboss(_shopBoosterCounts[i], new Color(0.45f, 0.04f, 0.04f, 0.9f));
                _shopBoosterButtons[i] = UiPremium.PriceButton(card.transform, Loc.Number(s.Boosters.Cost(type)), UiPremium.Green, () =>
                {
                    if (s.Boosters.Buy(type)) _app.Audio.Play(Sfx.Coins);
                    else { _app.Audio.Play(Sfx.Invalid); Toast("Not enough coins"); }
                }, 180f, 84f, true);
                UiKit.Place((RectTransform)_shopBoosterButtons[i].transform, 0.5f, 0f, 0f, 20f, 180f, 84f);
            }
            y += 316f + 34f;

            // Remove ads.
            if (removeAds != null)
            {
                StoreProduct p = removeAds;
                Image tile = UiPremium.MakeTile(rest, "RemoveAds", 0.5f, 1f, 0f, -y, ShopWidth, 150f);
                if (UiKit.Art("no_ads") != null) UiKit.AddIcon(tile.transform, "no_ads", 136f, 0f, 0.5f, 86f, 4f);
                else
                {
                    Image noAds = UiKit.MakeImage(tile.transform, "NoAds", UiPremium.Round, UiPremium.Red);
                    UiKit.Place(noAds.rectTransform, 0f, 0.5f, 30f, 4f, 112f, 112f);
                    Text ad = UiKit.MakeText(noAds.transform, "AD", 40, Color.white);
                    UiKit.Stretch(ad.rectTransform, 0f, 6f, 0f, 0f);
                    UiKit.Emboss(ad, new Color(0.45f, 0.04f, 0.04f, 0.9f));
                }
                Text t = UiKit.MakeText(tile.transform, p.Title, 44, UiPremium.Ink, TextAnchor.MiddleLeft);
                UiKit.Stretch(t.rectTransform, 170f, 62f, 290f, 14f);
                Text sub = UiKit.MakeText(tile.transform, "Play without ad breaks", 30, new Color(0.55f, 0.38f, 0.22f), TextAnchor.MiddleLeft);
                UiKit.Stretch(sub.rectTransform, 170f, 18f, 290f, 82f);
                _removeAdsButton = UiPremium.PriceButton(tile.transform, p.PriceLabel, UiPremium.Green, () => BuyProduct(p), 240f, 100f, false);
                UiKit.Place((RectTransform)_removeAdsButton.transform, 1f, 0.5f, -26f, 4f, 240f, 100f);
                y += 150f;
            }
            return y + 40f;
        }

        /// <summary>A section heading at y (measured down from the top of parent). Returns the y under it.</summary>
        private static float ShopHeading(RectTransform parent, string label, float y)
        {
            Text head = UiPremium.Heading(parent, label, 44, Color.white, UiPremium.DeepBlue);
            UiKit.Place(head.rectTransform, 0.5f, 1f, 0f, -y, 600f, 60f);
            return y + 60f;
        }

        /// <summary>A gold-rimmed card on a deep board with a soft sheen across its top and turning rays behind its art.</summary>
        private static RectTransform GoldCard(RectTransform parent, string name, float y, float w, float h, Color board, float raysX)
        {
            RectTransform card = UiKit.Place(UiKit.MakeRect(name, parent), 0.5f, 1f, 0f, -y, w, h);
            Image rim = UiKit.MakeImage(card, "Rim", UiKit.Rounded, new Color(1f, 0.76f, 0.22f));
            UiKit.Stretch(rim.rectTransform);
            rim.pixelsPerUnitMultiplier = 0.5f;
            var drop = rim.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0.02f, 0.06f, 0.20f, 0.4f);
            drop.effectDistance = new Vector2(0f, -8f);
            Image inner = UiKit.MakeImage(card, "Board", UiKit.Rounded, board);
            UiKit.Stretch(inner.rectTransform, 9f, 9f, 9f, 9f);
            inner.pixelsPerUnitMultiplier = 0.55f;
            Image sheen = UiKit.MakeImage(card, "Sheen", UiKit.Rounded, new Color(0.45f, 0.62f, 1f, 0.30f));
            UiKit.Place(sheen.rectTransform, 0.5f, 1f, 0f, -9f, w - 18f, 150f);
            sheen.pixelsPerUnitMultiplier = 0.55f;
            UiPremium.Rays(card, 560f, raysX, 0f, 0.85f);
            return card;
        }

        /// <summary>The featured coin pack: a wide gold-rimmed navy card, the art on turning rays, the value flag.</summary>
        private void ShopFeatured(RectTransform parent, StoreProduct p, List<StoreProduct> packs, float y)
        {
            RectTransform card = GoldCard(parent, "Featured", y, ShopWidth, 330f, FeaturedBoard, -262f);
            Sprite bag = UiKit.Art("coin_bag");
            Image art = UiKit.MakeImage(card, "Art", bag != null ? bag : UiKit.Icon("chest"), Color.white);
            art.preserveAspect = true;
            UiKit.Place(art.rectTransform, 0.5f, 0.5f, -262f, 4f, 290f, 290f);
            art.gameObject.AddComponent<Bob>().Height = 7f;
            Text title = UiPremium.Heading(card, p.Title, 42, Color.white, UiPremium.DeepBlue);
            UiKit.Place(title.rectTransform, 0.5f, 1f, 150f, -34f, 560f, 56f);
            UiKit.AddIcon(card, "coin", 92f, 0.5f, 0.5f, 6f, 20f);
            Text amount = UiPremium.Heading(card, "+" + Loc.Number(p.Coins), 96, UiPremium.Gold, new Color(0.48f, 0.24f, 0.02f, 1f));
            UiKit.Place(amount.rectTransform, 0.5f, 0.5f, 222f, 20f, 330f, 110f);
            amount.alignment = TextAnchor.MiddleLeft;
            Button buy = UiPremium.PriceButton(card, p.PriceLabel, UiPremium.Green, () => BuyProduct(p), 330f, 110f, false);
            UiKit.Place((RectTransform)buy.transform, 0.5f, 0f, 150f, 30f, 330f, 110f);
            _priceButtons[p.Id] = buy;
            ShineSweep.Add(buy, 0.4f);
            // The bundles carry BEST VALUE now; the coin pack keeps how much more it gives than the smallest one.
            int bonus = ValueBonus(p, packs);
            if (bonus >= 5) UiPremium.Flag(card, Loc.F("+{0}% more", bonus), UiPremium.Green, 1f, 1f, -26f, 26f, 340f);
        }

        /// <summary>How many percent more coins per money the pack gives than the smallest one (0 if unknown).</summary>
        private static int ValueBonus(StoreProduct p, List<StoreProduct> packs)
        {
            StoreProduct smallest = packs[packs.Count - 1];
            float price, basePrice;
            if (smallest == p || !TryPrice(p.PriceLabel, out price) || !TryPrice(smallest.PriceLabel, out basePrice)) return 0;
            if (price <= 0f || basePrice <= 0f || smallest.Coins <= 0) return 0;
            float ratio = (p.Coins / price) / (smallest.Coins / basePrice);
            return Mathf.RoundToInt((ratio - 1f) * 20f) * 5;
        }

        private static bool TryPrice(string label, out float price)
        {
            var digits = new System.Text.StringBuilder();
            foreach (char c in label ?? "") if (char.IsDigit(c) || c == '.' || c == ',') digits.Append(c == ',' ? '.' : c);
            return float.TryParse(digits.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out price);
        }

        private void ShopPack(RectTransform parent, StoreProduct p, float x, float y, float w)
        {
            // The name rides on a flag over the top edge, so art, amount and button each get their own band.
            Image card = UiPremium.MakeTile(parent, "Pack", 0.5f, 1f, x, -y, w, 330f);
            UiPremium.Rays(card.transform, 300f, 0f, 68f, 0.6f);
            Image art = UiKit.MakeImage(card.transform, "Art", UiKit.Icon("coins"), Color.white);
            art.preserveAspect = true;
            UiKit.Place(art.rectTransform, 0.5f, 0.5f, 0f, 68f, 140f, 130f);
            art.gameObject.AddComponent<Bob>().Height = 4f;
            UiPremium.Flag(card.transform, p.Title, UiPremium.Blue, 0.5f, 1f, 0f, 26f, w - 70f);
            Text amount = UiPremium.Heading(card.transform, "+" + Loc.Number(p.Coins), 58, UiPremium.Gold, new Color(0.48f, 0.24f, 0.02f, 1f));
            UiKit.Place(amount.rectTransform, 0.5f, 0f, 0f, 108f, w, 62f);
            Button buy = UiPremium.PriceButton(card.transform, p.PriceLabel, UiPremium.Green, () => BuyProduct(p), w - 60f, 92f, false);
            UiKit.Place((RectTransform)buy.transform, 0.5f, 0f, 0f, 16f, w - 60f, 92f);
            _priceButtons[p.Id] = buy;
        }

        private void ShopFreeCoins(RectTransform parent, float x, float y, float w)
        {
            Image card = UiPremium.MakeTile(parent, "FreeCoins", 0.5f, 1f, x, -y, w, 330f);
            UiPremium.Rays(card.transform, 300f, 0f, 68f, 0.6f);
            Image art = UiKit.AddIcon(card.transform, UiKit.Art("video_coins") != null ? "video_coins" : "gift", 140f, 0.5f, 0.5f, 0f, 68f);
            art.gameObject.AddComponent<Bob>().Height = 4f;
            UiPremium.Flag(card.transform, "FREE", UiPremium.Green, 0.5f, 1f, 0f, 26f, w - 70f);
            Text amount = UiPremium.Heading(card.transform, "+" + Loc.Number(_app.Services.Config.RewardedAdCoins), 58, UiPremium.Gold, new Color(0.48f, 0.24f, 0.02f, 1f));
            UiKit.Place(amount.rectTransform, 0.5f, 0f, 0f, 108f, w, 62f);
            Button watch = Btn(card.transform, "Watch", UiPremium.Orange, WatchAdForCoins, w - 60f, 92f, 44);
            UiKit.Place((RectTransform)watch.transform, 0.5f, 0f, 0f, 16f, w - 60f, 92f);
        }

        /// <summary>A bundle row: its art on turning rays, the name, the coins, what else it holds, and the price.</summary>
        private void ShopBundle(RectTransform parent, StoreProduct p, float y, string flag)
        {
            Image card = UiPremium.MakeTile(parent, "Bundle", 0.5f, 1f, 0f, -y, ShopWidth, BundleHeight);
            UiPremium.Rays(card.transform, 300f, -346f, 0f, 0.6f);
            Sprite sprite = PackArt(p);
            Image art = UiKit.MakeImage(card.transform, "Art", sprite != null ? sprite : UiKit.Icon("coins"), Color.white);
            art.preserveAspect = true;
            UiKit.Place(art.rectTransform, 0.5f, 0.5f, -346f, 0f, 190f, 190f);
            art.gameObject.AddComponent<Bob>().Height = 4f;
            Text title = UiKit.MakeText(card.transform, p.Title, 38, UiPremium.Ink, TextAnchor.MiddleLeft);
            UiKit.Place(title.rectTransform, 0f, 1f, 226f, -18f, 380f, 52f);
            UiKit.OneLine(title, 38, 22);
            UiKit.AddIcon(card.transform, "coin", 64f, 0.5f, 0.5f, -208f, 12f);
            Text amount = UiPremium.Heading(card.transform, "+" + Loc.Number(p.Coins), 62, UiPremium.Gold, new Color(0.48f, 0.24f, 0.02f, 1f));
            UiKit.Place(amount.rectTransform, 0.5f, 0.5f, -14f, 12f, 320f, 72f);
            amount.alignment = TextAnchor.MiddleLeft;
            BundleStrip(card.transform, p, -206f, -66f, 62f, 80f);
            Button buy = UiPremium.PriceButton(card.transform, p.PriceLabel, UiPremium.Green, () => BuyProduct(p), 250f, 112f, false);
            UiKit.Place((RectTransform)buy.transform, 1f, 0.5f, -24f, -6f, 250f, 112f);
            _priceButtons[p.Id] = buy;
            if (flag != null) UiPremium.Flag(card.transform, flag, flag == "BEST VALUE" ? UiPremium.Red : UiPremium.Orange, 1f, 1f, -24f, 26f, 300f);
        }

        /// <summary>
        /// The picture of a pack, each a little richer than the one before (MetroSort-Media/Magaza-Paket-Promptu.md):
        /// a gift box, a suitcase, the conductor's satchel, the station master's wagon. Null for other products.
        /// </summary>
        private static Sprite PackArt(StoreProduct p)
        {
            switch (p.Id)
            {
                case StoreCatalog.StarterPack: return UiKit.Art("pack_starter");
                case StoreCatalog.BundleSmall: return UiKit.Art("pack_traveller");
                case StoreCatalog.BundleMedium: return UiKit.Art("pack_conductor");
                case StoreCatalog.BundleLarge: return UiKit.Art("pack_station");
                default: return null;
            }
        }

        /// <summary>
        /// What a pack holds besides coins, in a row whose first item is centred at (x, y) in parent: each booster
        /// on its coloured disc with an "xN" badge, then a heart with the infinity sign and the hours of unlimited lives.
        /// </summary>
        private static void BundleStrip(Transform parent, StoreProduct p, float x, float y, float size, float step)
        {
            for (int i = 0; i < 4; i++)
            {
                int n = p.Boosters != null && i < p.Boosters.Length ? p.Boosters[i] : 0;
                if (n <= 0) continue;
                Image disc = UiKit.MakeImage(parent, "Booster" + i, UiPremium.Round, BoosterColors[i]);
                UiKit.Place(disc.rectTransform, 0.5f, 0.5f, x, y, size, size);
                UiKit.AddIcon(disc.transform, BoosterIcon(i), size * 0.74f, 0.5f, 0.5f, 0f, size * 0.03f);
                CountBadge(disc.transform, "x" + n, size);
                x += step;
            }
            if (p.UnlimitedLivesMinutes > 0)
            {
                Image heart = UiKit.AddIcon(parent, "heart", size * 1.1f, 0.5f, 0.5f, x, y);
                UiKit.AddIcon(heart.transform, "infinity", size * 0.62f, 0.5f, 0.5f, 0f, size * 0.05f);
                CountBadge(heart.transform, Loc.F("{0} h", (p.UnlimitedLivesMinutes + 59) / 60), size);
            }
        }

        /// <summary>A small red pill hanging off the bottom-right corner of an item: "x6", "3 h".</summary>
        private static void CountBadge(Transform parent, string label, float size)
        {
            Image badge = UiKit.MakeImage(parent, "Count", UiPremium.Pill, UiPremium.Red);
            UiKit.Place(badge.rectTransform, 1f, 0f, size * 0.24f, -size * 0.12f, size * 0.82f, size * 0.48f);
            int font = Mathf.RoundToInt(size * 0.32f);
            Text t = UiKit.MakeText(badge.transform, label, font, Color.white);
            UiKit.Stretch(t.rectTransform, 6f, 2f, 6f, 0f);
            UiKit.OneLine(t, font, 12);
            UiKit.Emboss(t, new Color(0.45f, 0.04f, 0.04f, 0.9f));
        }

        /// <summary>The starter offer's card at the top of the shop: purple and gold, with its countdown.</summary>
        private void ShopStarter(RectTransform section)
        {
            StoreProduct p = StoreCatalog.Find(StoreCatalog.StarterPack);
            if (p == null) return;
            RectTransform card = GoldCard(section, "StarterCard", 40f, ShopWidth, 400f, StarterBoard, -262f);
            Sprite pack = PackArt(p);
            Image art = UiKit.MakeImage(card, "Art", pack != null ? pack : UiKit.Icon("gift"), Color.white);
            art.preserveAspect = true;
            UiKit.Place(art.rectTransform, 0.5f, 0.5f, -262f, -4f, 280f, 280f);
            art.gameObject.AddComponent<Bob>().Height = 7f;
            UiPremium.Flag(card, "ONE-TIME OFFER", UiPremium.Red, 0f, 1f, 26f, 26f, 360f);
            Image pill = UiKit.MakeImage(card, "Timer", UiPremium.Pill, new Color(0.05f, 0.10f, 0.30f, 0.92f));
            UiKit.Place(pill.rectTransform, 1f, 1f, -26f, -24f, 330f, 62f);
            _shopStarterTimer = UiPremium.Heading(pill.transform, "", 32, Color.white, UiPremium.DeepBlue);
            UiKit.Stretch(_shopStarterTimer.rectTransform, 16f, 2f, 16f, 2f);
            UiKit.OneLine(_shopStarterTimer, 32, 18);
            Text title = UiPremium.Heading(card, p.Title, 46, Color.white, UiPremium.DeepBlue);
            UiKit.Place(title.rectTransform, 0.5f, 0.5f, 165f, 86f, 520f, 56f);
            UiKit.OneLine(title, 46, 26);
            UiKit.AddIcon(card, "coin", 76f, 0.5f, 0.5f, 12f, 20f);
            Text amount = UiPremium.Heading(card, "+" + Loc.Number(p.Coins), 78, UiPremium.Gold, new Color(0.48f, 0.24f, 0.02f, 1f));
            UiKit.Place(amount.rectTransform, 0.5f, 0.5f, 216f, 20f, 320f, 90f);
            amount.alignment = TextAnchor.MiddleLeft;
            BundleStrip(card, p, -46f, -54f, 66f, 84f);
            Button buy = UiPremium.PriceButton(card, p.PriceLabel, UiPremium.Green, () => BuyProduct(p), 440f, 90f, false);
            UiKit.Place((RectTransform)buy.transform, 0.5f, 0.5f, 165f, -150f, 440f, 90f);
            _priceButtons[p.Id] = buy;
            ShineSweep.Add(buy, 0.2f);
        }

        private void BuyProduct(StoreProduct p, Action<bool> after = null)
        {
            _app.Audio.Play(Sfx.Click);
            _app.Services.Store.Buy(p.Id, ok =>
            {
                if (ok && p.Consumable) RevealReward("chest", Loc.F("Thank you! {0} added", Loc.T(p.Title)), p.Coins);
                else
                {
                    if (ok) _app.Audio.Play(Sfx.Coins);
                    Toast(ok ? Loc.F("Thank you! {0} added", Loc.T(p.Title)) : "Purchase was not completed");
                }
                if (ok && p.OncePerPlayer) LayoutShop();
                if (after != null) after(ok);
            });
        }

        // ------------------------------------------------------------------ starter offer popup

        private GameObject _starterPopup;
        private Text _starterPopupTimer;
        private Action _starterThen;

        /// <summary>The starter pack, presented once when its offer starts (between levels or on the menu).</summary>
        private void BuildStarterOffer()
        {
            StoreProduct p = StoreCatalog.Find(StoreCatalog.StarterPack);
            if (p == null) return;
            RectTransform body;
            _starterPopup = UiPremium.Modal(_root, "StarterOffer", "Starter Pack", 900f, 1130f, () => { _app.Audio.Play(Sfx.Click); CloseStarterPopup(); }, out body);
            UiPremium.Rays(body, 640f, 0f, 0f, 0.8f);
            RectTransform rays = (RectTransform)body.Find("Rays");
            if (rays != null) { rays.anchorMin = rays.anchorMax = new Vector2(0.5f, 1f); rays.anchoredPosition = new Vector2(0f, -230f); }
            Sprite pack = PackArt(p);
            Image art = UiKit.MakeImage(body, "Art", pack != null ? pack : UiKit.Icon("gift"), Color.white);
            art.preserveAspect = true;
            UiKit.Place(art.rectTransform, 0.5f, 1f, 0f, -230f, 320f, 320f);
            art.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            art.gameObject.AddComponent<Bob>().Height = 8f;
            UiPremium.Flag(body, "ONE-TIME OFFER", UiPremium.Red, 0.5f, 1f, 0f, -24f, 420f);
            UiKit.AddIcon(body, "coin", 100f, 0.5f, 1f, -150f, -452f);
            Text amount = UiPremium.Heading(body, "+" + Loc.Number(p.Coins), 110, UiPremium.Gold, new Color(0.48f, 0.24f, 0.02f, 1f));
            UiKit.Place(amount.rectTransform, 0.5f, 1f, 90f, -410f, 380f, 120f);
            amount.alignment = TextAnchor.MiddleLeft;
            RectTransform strip = UiKit.Place(UiKit.MakeRect("Contents", body), 0.5f, 1f, 0f, -560f, 640f, 120f);
            BundleStrip(strip, p, -256f, 0f, 104f, 128f);
            Image pill = UiKit.MakeImage(body, "Timer", UiPremium.Pill, new Color(0.07f, 0.16f, 0.40f, 0.92f));
            UiKit.Place(pill.rectTransform, 0.5f, 1f, 0f, -724f, 560f, 76f);
            _starterPopupTimer = UiPremium.Heading(pill.transform, "", 40, Color.white, UiPremium.DeepBlue);
            UiKit.Stretch(_starterPopupTimer.rectTransform, 20f, 4f, 20f, 4f);
            UiKit.OneLine(_starterPopupTimer, 40, 22);
            Button buy = UiPremium.PriceButton(body, p.PriceLabel, UiPremium.Green, () => BuyProduct(p, ok =>
            {
                // Bought: the reward plays over the screen underneath; the player goes on from there.
                if (!ok) return;
                _starterThen = null;
                _starterPopup.SetActive(false);
            }), 620f, 130f, false);
            UiKit.Place((RectTransform)buy.transform, 0.5f, 1f, 0f, -834f, 620f, 130f);
            _priceButtons[p.Id + "#popup"] = buy;
            ShineSweep.Add(buy, 0.3f);
        }

        /// <summary>
        /// Presents the starter offer the first time it is due (the store starts its 48 hours then). then runs when
        /// the popup is closed without buying. False when nothing was shown.
        /// </summary>
        private bool OpenStarterOfferIfDue(Action then)
        {
            if (_starterPopup == null || _starterPopup.activeSelf || !_app.Services.Store.TryStartStarterOffer(Now())) return false;
            _app.Services.Analytics.Track(AnalyticsEvents.StarterOfferShown, new Dictionary<string, object> { { "level", _app.Services.Save.Data.HighestUnlocked } });
            _starterThen = then;
            RefreshStarter();
            _starterPopup.SetActive(true);
            _app.Audio.Play(Sfx.Achievement);
            return true;
        }

        private void CloseStarterPopup()
        {
            if (_starterPopup != null) _starterPopup.SetActive(false);
            Action then = _starterThen;
            _starterThen = null;
            if (then != null) then();
        }

        /// <summary>The starter offer's countdowns; once it is over its card leaves the shop and its popup closes.</summary>
        private void RefreshStarter()
        {
            if (_app == null || _shopContent == null) return;
            StoreManager store = _app.Services.Store;
            long now = Now();
            bool available = store.StarterAvailable(now);
            // Until the offer is presented (at its level) the pack simply sits in the shop, with no countdown.
            bool running = store.StarterTimerRunning;
            string left = Loc.F("Ends in {0}", Clock(store.StarterSecondsLeft(now)));
            foreach (Text timer in new[] { _shopStarterTimer, _starterPopupTimer })
            {
                if (timer == null) continue;
                timer.text = left;
                timer.transform.parent.gameObject.SetActive(running);
            }
            if (_shopStarter.gameObject.activeSelf != available) LayoutShop();
            if (!available && _starterPopup != null && _starterPopup.activeSelf) CloseStarterPopup();
        }

        private void BuildLevels()
        {
            // A full-screen map rather than a popup: the line's station painting fills the screen, its twenty stations
            // wind up it on a track, the conductor waits at the station the player is on, and a big Play button
            // starts it. Each line is one map; the arrows change line.
            Image back = UiKit.MakeImage(_root, "Levels", null, new Color(0f, 0f, 0f, 0f), true);
            UiKit.Stretch(back.rectTransform);
            _levels = back.gameObject;
            // A plain navy fill runs on past the safe area for the moment before the map is laid out.
            Image bleed = UiKit.MakeImage(back.transform, "Bleed", null, new Color(0.05f, 0.10f, 0.24f, 1f));
            UiKit.Stretch(bleed.rectTransform, -400f, -400f, -400f, -400f);

            // The map fills the whole screen, under the notch and the home bar too (its edges are set to the screen's
            // in ShowLevelsPage); the ribbon and the buttons float over it.
            RectTransform viewport = UiKit.Stretch(UiKit.MakeRect("Viewport", back.transform));
            Image catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            _levelsGrid = UiKit.MakeRect("Map", viewport);
            _levelsGrid.anchorMin = new Vector2(0f, 0f);
            _levelsGrid.anchorMax = new Vector2(1f, 0f);
            _levelsGrid.pivot = new Vector2(0.5f, 0f);
            _levelsGrid.anchoredPosition = Vector2.zero;
            _levelsScroll = viewport.gameObject.AddComponent<ScrollRect>();
            _levelsScroll.content = _levelsGrid;
            _levelsScroll.viewport = viewport;
            _levelsScroll.horizontal = false;
            _levelsScroll.movementType = ScrollRect.MovementType.Elastic;
            _levelsScroll.scrollSensitivity = 30f;

            // Top: close, and the line's name on the ribbon.
            Button close = UiPremium.MakeRoundButton(back.transform, UiPremium.Close, Color.white, () => { _app.Audio.Play(Sfx.Click); _levels.SetActive(false); }, 112f);
            UiKit.Place((RectTransform)close.transform, 1f, 1f, -36f, -60f, 112f, 112f);
            Image ribbon = UiPremium.Ribbon(back.transform, "", 700f, 0f, -48f);
            ribbon.rectTransform.anchoredPosition = new Vector2(0f, -110f);
            _levelsBannerName = ribbon.GetComponentInChildren<Text>();
            UiKit.OneLine(_levelsBannerName, 60, 28);

            // Bottom: line arrows round the page label, and the big Play button for the current level.
            // Starting a level hides the map through the state change, so a refused start (no lives) keeps it.
            _levelsPlay = Btn(back.transform, "", Palette.UiGreen, () =>
            {
                _app.Audio.Play(Sfx.Click);
                StartLevelChecked(_app.CurrentLevelId);
            }, 640f, 150f, 64);
            UiKit.Place((RectTransform)_levelsPlay.transform, 0.5f, 0f, 0f, 150f, 640f, 150f);
            ArtButton(_levelsPlay, "btn_green");
            _levelsPlay.GetComponent<PressScale>().Breathe = 0.03f;
            _levelsPrev = UiPremium.MakeRoundButton(back.transform, UiPremium.Round, UiPremium.Blue, () => { _app.Audio.Play(Sfx.Click); ShowLevelsPage(_levelsPage - 1); }, 110f);
            UiKit.Place((RectTransform)_levelsPrev.transform, 0f, 0f, 40f, 40f, 110f, 110f);
            Text prev = UiPremium.Heading(_levelsPrev.transform, "<", 64, Color.white, UiPremium.DeepBlue);
            UiKit.Stretch(prev.rectTransform, 0f, 8f, 6f, 0f);
            _levelsNext = UiPremium.MakeRoundButton(back.transform, UiPremium.Round, UiPremium.Blue, () => { _app.Audio.Play(Sfx.Click); ShowLevelsPage(_levelsPage + 1); }, 110f);
            UiKit.Place((RectTransform)_levelsNext.transform, 1f, 0f, -40f, 40f, 110f, 110f);
            Text next = UiPremium.Heading(_levelsNext.transform, ">", 64, Color.white, UiPremium.DeepBlue);
            UiKit.Stretch(next.rectTransform, 6f, 8f, 0f, 0f);
            _levelsPageLabel = UiPremium.Heading(back.transform, "", 40, Color.white, UiPremium.DeepBlue);
            UiKit.Place(_levelsPageLabel.rectTransform, 0.5f, 0f, 0f, 62f, 500f, 60f);
            back.gameObject.SetActive(false);
        }

        // Station spots on the level map, first at the bottom: the track swings left and right as it climbs.
        private const float MapStep = 190f, MapFoot = 130f;
        private static Vector2 MapSpot(int index)
        {
            return new Vector2(Mathf.Sin(index * 0.85f) * 270f, MapFoot + index * MapStep);
        }

        // The win card's rows, measured down from its top edge, and the star chest bar's length.
        private const float WinPlateY = 222f, WinStarsY = 360f, WinHeroY = 600f, WinCoinsY = 800f, WinChestY = 930f,
            WinDoubleY = 1075f, WinNextY = 1215f, WinPromoY = 1385f, ChestTrackWidth = 520f;

        private RectTransform _winStage, _winCard, _winRibbon, _winHero, _winBankHolder, _chestTrack, _chestFill, _chestStar;
        private Text _winTitle, _winBank, _winDoubleAmount, _chestCount;
        private Button _winNext;
        private int _winReward;

        private void BuildWin()
        {
            // A sunny station hall in a gold frame (Art/win_frame, from MetroSort-Media/Gorseller/kazanma-cerceve.png)
            // with golden light bursting behind it: the title on a green plaque, the stars under it, the cheering
            // conductor on the lit platform, the reward on the navy plaque, then the chest bar and the buttons.
            Image dim = UiKit.MakeImage(_root, "LevelComplete", null, new Color(0f, 0f, 0f, 0f), true);
            UiKit.Stretch(dim.rectTransform);
            Image shade = UiKit.MakeImage(dim.transform, "Dim", null, new Color(0.02f, 0.05f, 0.15f, 0.88f));
            UiKit.Stretch(shade.rectTransform, -400f, -400f, -400f, -400f);
            _win = dim.gameObject;
            _winStage = UiKit.Place(UiKit.MakeRect("Stage", dim.transform), 0.5f, 0.5f, 0f, 0f, 1000f, 1700f);
            RectTransform stage = _winStage;
            Color clear = new Color(1f, 1f, 1f, 0f);

            // The golden burst (Art/win_glow, from kazanma-isik.png) and rays turn behind the card's top.
            UiPremium.Rays(stage, 1500f, 0f, 420f, 0.30f);
            Sprite glowArt = UiKit.Art("win_glow");
            if (glowArt != null)
            {
                Image glow = UiKit.MakeImage(stage, "Glow", glowArt, Color.white);
                glow.preserveAspect = true;
                UiKit.Place(glow.rectTransform, 0.5f, 0.5f, 0f, 420f, 1400f, 1400f);
                glow.gameObject.AddComponent<Spin>().DegreesPerSecond = -6f;
            }

            Sprite frame = UiKit.Art("win_frame");
            Image panel = UiKit.MakeImage(stage, "Panel", frame != null ? frame : UiPremium.Panel, Color.white, true);
            panel.type = Image.Type.Sliced;
            panel.pixelsPerUnitMultiplier = frame != null ? frame.rect.width / LoseCardWidth : 0.8f;
            _winCard = UiKit.Place(panel.rectTransform, 0.5f, 0.5f, 0f, 0f, LoseCardWidth, 1480f);
            var panelShadow = panel.gameObject.AddComponent<Shadow>();
            panelShadow.effectColor = new Color(0f, 0f, 0.05f, 0.5f);
            panelShadow.effectDistance = new Vector2(0f, -18f);
            Transform card = _winCard;

            // The title plaque hanging from the brass rods says how well it went: Good, Great or Amazing.
            Sprite plate = UiKit.Art("win_title_plate");
            Image titlePlate = UiKit.MakeImage(card, "Title", plate != null ? plate : UiKit.ButtonSprite, plate != null ? Color.white : UiPremium.Green);
            titlePlate.preserveAspect = plate != null;
            _winRibbon = titlePlate.rectTransform;
            FromTop(_winRibbon, 0f, WinPlateY, 660f, 123f);
            _winTitle = UiPremium.Heading(titlePlate.transform, "", 60, new Color(1f, 0.96f, 0.80f), new Color(0.02f, 0.24f, 0.08f, 0.95f));
            UiKit.Stretch(_winTitle.rectTransform, 80f, 12f, 80f, 8f);
            UiKit.OneLine(_winTitle, 60, 28);

            // The cheering conductor on the sunlit spot of the platform.
            Sprite cheer = UiKit.Art("conductor_cheer");
            RectTransform hero = UiKit.MakeRect("Hero", card);
            FromTop(hero, 0f, WinHeroY, 340f, 340f);
            _winHero = hero;
            if (cheer != null)
            {
                Image guide = UiKit.MakeImage(hero, "Conductor", cheer, Color.white);
                guide.preserveAspect = true;
                UiKit.Stretch(guide.rectTransform);
                guide.gameObject.AddComponent<Bob>().Height = 8f;
            }

            // Three stars in an arc under the plaque, the middle one bigger; an empty slot stays a dim star.
            for (int i = 0; i < 3; i++)
            {
                bool middle = i == 1;
                float size = middle ? 190f : 150f;
                _winStars[i] = UiKit.MakeImage(card, "Star" + i, UiKit.Icon("star"), Color.white);
                _winStars[i].preserveAspect = true;
                FromTop(_winStars[i].rectTransform, (i - 1) * 190f, middle ? WinStarsY - 10f : WinStarsY + 22f, size, size);
                _winStars[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (1 - i) * 12f);
                _winStarSpins[i] = UiKit.MakeFlipBook(_winStars[i].transform, "star_spin", size * 1.15f);
                if (_winStarSpins[i] != null) _winStarSpins[i].Interval = 3.5f + i * 0.6f;
            }

            // The reward on the navy plaque: the turning coin and the amount in gold, counting up.
            Sprite infoArt = UiKit.Art("lose_info_plate");
            _winChip = UiKit.MakeImage(card, "Reward", infoArt != null ? infoArt : UiPremium.Pill, infoArt != null ? Color.white : new Color(0.08f, 0.15f, 0.38f, 0.96f));
            _winChip.preserveAspect = infoArt != null;
            FromTop(_winChip.rectTransform, 0f, WinCoinsY, 520f, 76f);
            _winCoins = UiPremium.Heading(_winChip.transform, "", 56, UiPremium.Gold, new Color(0.40f, 0.18f, 0.0f, 1f));
            UiKit.Place(_winCoins.rectTransform, 0.5f, 0.5f, 34f, 2f, 400f, 76f);
            _winCoins.horizontalOverflow = HorizontalWrapMode.Overflow;
            _winCoinSpin = UiKit.MakeFlipBook(_winChip.transform, "coin_spin", 92f);
            if (_winCoinSpin != null) _winCoinSpin.Loop = true;

            // Star chest: a slim bar that fills with the level's new stars, the chest waiting at its end.
            RectTransform chestRow = UiKit.MakeRect("StarChest", card);
            FromTop(chestRow, 0f, WinChestY, 800f, 170f);
            Text chestTitle = UiPremium.Heading(chestRow, "Star Chest", 32, new Color(1f, 0.90f, 0.50f), new Color(0.03f, 0.06f, 0.20f, 0.95f));
            UiKit.Place(chestTitle.rectTransform, 0f, 0.5f, 70f, 44f, 420f, 46f);
            chestTitle.alignment = TextAnchor.MiddleLeft;
            Image track = UiKit.MakeImage(chestRow, "Track", UiPremium.Pill, new Color(0.02f, 0.06f, 0.20f, 0.92f));
            _chestTrack = UiKit.Place(track.rectTransform, 0f, 0.5f, 40f, -10f, ChestTrackWidth + 12f, 60f);
            Image fill = UiKit.MakeImage(track.transform, "Fill", UiPremium.Pill, UiPremium.Gold);
            _chestFill = UiKit.Place(fill.rectTransform, 0f, 0.5f, 6f, 0f, 48f, 48f);
            _chestCount = UiPremium.Heading(track.transform, "", 34, Color.white, new Color(0.03f, 0.06f, 0.20f, 0.95f));
            UiKit.Stretch(_chestCount.rectTransform, 60f, 2f, 40f, 0f);
            Image barStar = UiKit.AddIcon(track.transform, "star", 84f, 0f, 0.5f, 4f, 4f);
            _chestStar = barStar.rectTransform;
            UiPremium.Rays(chestRow, 260f, 300f, 0f, 0.5f);
            Sprite chestArt = UiKit.Art("chest");
            Image chestIcon = UiKit.MakeImage(chestRow, "Chest", chestArt != null ? chestArt : UiKit.Icon("gift"), Color.white);
            chestIcon.preserveAspect = true;
            _chestIcon = UiKit.Place(chestIcon.rectTransform, 0.5f, 0.5f, 300f, 8f, 165f, 165f);
            _chestIdle = chestIcon.gameObject.AddComponent<ChestIdle>();
            _chestPrize = UiPremium.Heading(chestRow, "", 32, UiPremium.Gold, new Color(0.40f, 0.18f, 0.0f, 1f));
            UiKit.Place(_chestPrize.rectTransform, 0.5f, 0.5f, 300f, -74f, 200f, 44f);

            // Double the reward for a video: the orange button, a red play badge, a divider, the new amount on a chip.
            _winAdButton = Btn(card, "Double it", UiPremium.Orange, OnDoubleReward, 800f, 112f, 46);
            FromTop((RectTransform)_winAdButton.transform, 0f, WinDoubleY, 800f, 112f);
            if (!ArtButton(_winAdButton, "btn_orange")) GoldRim(_winAdButton);
            Image video = UiKit.MakeImage(_winAdButton.transform, "Video", UiKit.Rounded, new Color(0.88f, 0.16f, 0.22f));
            UiKit.Place(video.rectTransform, 0f, 0.5f, 40f, 4f, 92f, 70f);
            UiKit.AddIcon(video.transform, "play", 42f, 0.5f, 0.5f, 3f, 0f);
            Divider(_winAdButton.transform, 156f, 66f);
            UiKit.Stretch(UiKit.LabelOf(_winAdButton).rectTransform, 166f, 10f, 262f, 6f);
            Divider(_winAdButton.transform, 800f - 252f, 66f);
            RectTransform doubled = UiKit.Place(UiKit.MakeRect("Amount", _winAdButton.transform), 1f, 0.5f, -36f, 4f, 196f, 72f);
            Image doubledChip = UiKit.MakeImage(doubled, "Chip", UiPremium.Pill, new Color(1f, 0.98f, 0.92f, 0.98f));
            UiKit.Stretch(doubledChip.rectTransform);
            UiKit.AddIcon(doubled, "coin", 56f, 0f, 0.5f, 36f, 0f);
            _winDoubleAmount = UiPremium.Heading(doubled, "", 42, new Color(0.62f, 0.34f, 0.02f), clear);
            UiKit.Stretch(_winDoubleAmount.rectTransform, 66f, 2f, 14f, 2f);
            _winAdButton.gameObject.SetActive(false);

            // The one big call to action: on to the next level, named.
            _winNext = Btn(card, "Continue", Palette.UiGreen, OnContinue, 800f, 150f, 64);
            FromTop((RectTransform)_winNext.transform, 0f, WinNextY, 800f, 150f);
            if (!ArtButton(_winNext, "btn_green")) GoldRim(_winNext);
            _winNext.GetComponent<PressScale>().Breathe = 0.03f;

            // Home is small, up in the corner level with the coin counter (both placed beside the bar's in ShowWin).
            _winHome = UiPremium.MakeRoundButton(dim.transform, UiPremium.Round, UiPremium.Blue, () => { _app.Audio.Play(Sfx.Click); _app.GoToMenu(); }, 110f);
            _winHome.name = "Button_Home";
            UiKit.Place((RectTransform)_winHome.transform, 0f, 1f, 100f, -100f, 110f, 110f);
            ((RectTransform)_winHome.transform).pivot = new Vector2(0.5f, 0.5f);
            ArtRound(_winHome);
            UiPremium.House(_winHome.transform, 66f, HomeDoor);
            _winBank = CoinPill(dim.transform, 1f, 1f, -20f, -40f);
            _winBankHolder = (RectTransform)_winBank.transform.parent;
            Transform bankPlus = _winBankHolder.Find("RoundButton");
            if (bankPlus != null) Destroy(bankPlus.gameObject);

            // One of the studio's other games, on every fifth level only: icon, a line and a small Get button.
            _winPromo = UiKit.MakeRect("MoreGame", card);
            FromTop(_winPromo, 0f, WinPromoY, 780f, 112f);
            Image promoPaper = UiKit.MakeImage(_winPromo, "Paper", UiKit.Rounded, new Color(1f, 0.98f, 0.93f));
            UiKit.Stretch(promoPaper.rectTransform);
            _winPromoIcon = UiKit.MakeImage(_winPromo, "Icon", null, Color.white);
            _winPromoIcon.preserveAspect = true;
            UiKit.Place(_winPromoIcon.rectTransform, 0f, 0.5f, 12f, 0f, 90f, 90f);
            _winPromoText = UiPremium.Heading(_winPromo, "", 34, new Color(0.09f, 0.16f, 0.38f), new Color(1f, 1f, 1f, 0f));
            UiKit.Place(_winPromoText.rectTransform, 0f, 0.5f, 118f, 0f, 440f, 86f);
            _winPromoText.alignment = TextAnchor.MiddleLeft;
            UiKit.OneLine(_winPromoText, 34, 20);
            Button promoGet = Btn(_winPromo, "Get", Palette.UiGreen, () => OpenStore(_winPromoGame), 180f, 80f, 36);
            UiKit.Place((RectTransform)promoGet.transform, 1f, 0.5f, -14f, 0f, 180f, 80f);
            ArtButton(promoGet, "btn_green");
            _winPromo.gameObject.SetActive(false);
            dim.gameObject.SetActive(false);
        }

        /// <summary>
        /// Gives a button the painted face (Art/btn_green, btn_orange, btn_blue, cut from MetroSort-Media/Gorseller/
        /// buton-*.png). Its rounded ends are the sprite's slice borders, scaled to the button's height, so it can
        /// be any width. False when the art is missing.
        /// </summary>
        private static bool ArtButton(Button button, string art)
        {
            Sprite face = UiKit.Art(art);
            if (face == null) return false;
            var img = (Image)button.targetGraphic;
            img.sprite = face;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.pixelsPerUnitMultiplier = face.rect.height / ((RectTransform)button.transform).sizeDelta.y;
            return true;
        }

        /// <summary>The painted round face (Art/btn_round) for the small round buttons.</summary>
        private static void ArtRound(Button button)
        {
            Sprite face = UiKit.Art("btn_round");
            if (face == null) return;
            var img = (Image)button.targetGraphic;
            img.sprite = face;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
        }

        /// <summary>The gold of the double-reward video button.</summary>
        private static readonly Color WinGold = new Color(1f, 0.70f, 0.10f);

        /// <summary>The door of the white house on the blue home buttons: a deeper blue than the button.</summary>
        private static readonly Color HomeDoor = new Color(0.10f, 0.33f, 0.74f);

        /// <summary>
        /// Turns a video button's label into the reward itself, "+40" with a coin after it, centred in the space
        /// right of the video icon (as reward buttons do in the big puzzle games).
        /// </summary>
        private static void RewardAmount(Button button, float width)
        {
            Text amount = UiKit.LabelOf(button);
            amount.resizeTextForBestFit = false;
            amount.horizontalOverflow = HorizontalWrapMode.Overflow;
            amount.alignment = TextAnchor.MiddleLeft;
            const float coin = 66f, gap = 6f, iconSpace = 112f, rightPad = 18f;
            float textWidth = amount.preferredWidth;
            float left = iconSpace + (width - rightPad - iconSpace - (textWidth + gap + coin)) * 0.5f;
            UiKit.Place(amount.rectTransform, 0f, 0.5f, left, 5f, textWidth + 4f, 100f);
            Image icon = UiKit.AddIcon(button.transform, "coin", coin, 0f, 0.5f, left + textWidth + gap + coin * 0.5f, 5f);
            var shadow = icon.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.45f, 0.20f, 0.02f, 0.55f);
            shadow.effectDistance = new Vector2(0f, -4f);
        }

        /// <summary>Recolours a button made by UiKit.MakeButton, its label's outline included.</summary>
        private static void TintButton(Button b, Color c)
        {
            var img = b.targetGraphic as Image;
            if (img == null || img.color == c) return;
            img.color = c;
            Text label = UiKit.LabelOf(b);
            if (label == null) return;
            var ink = new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f, 0.9f);
            foreach (Shadow fx in label.GetComponents<Shadow>())
                fx.effectColor = fx is Outline ? ink : new Color(ink.r, ink.g, ink.b, 0.55f);
        }


        // ------------------------------------------------------------------ the studio's other games

        private Button _moreGamesButton;
        private Image _dailyBadge;
        private GameObject _moreGames;
        private RectTransform _moreGamesBody, _winPromo;
        private Image _winPromoIcon;
        private Text _winPromoText;
        private StudioGame _winPromoGame;

        private void BuildMoreGames()
        {
            _moreGames = UiPremium.Modal(_root, "MoreGames", "Our Games", 1000f, 1240f, () => { _app.Audio.Play(Sfx.Click); _moreGames.SetActive(false); }, out _moreGamesBody);
            _moreGames.SetActive(false);
            _app.MoreGames.Changed += RefreshMoreGames;
            RefreshMoreGames();
        }

        private void OpenMoreGames()
        {
            RefreshMoreGames();
            _moreGames.SetActive(true);
        }

        private void OpenStore(StudioGame game)
        {
            if (game == null || string.IsNullOrEmpty(game.StoreUrl)) return;
            _app.Services.Analytics.Track(AnalyticsEvents.MoreGamesOpened, new Dictionary<string, object> { { "game", game.Slug } });
            Application.OpenURL(game.StoreUrl);
        }

        /// <summary>Rebuilds the shelf (the list is short) and shows or hides the menu button.</summary>
        private void RefreshMoreGames()
        {
            if (_moreGamesBody == null) return;
            List<StudioGame> games = _app.MoreGames.Games;
            _moreGamesButton.gameObject.SetActive(games.Count > 0);
            for (int i = _moreGamesBody.childCount - 1; i >= 0; i--) Destroy(_moreGamesBody.GetChild(i).gameObject);
            // The card is as tall as its list.
            ((RectTransform)_moreGamesBody.parent).sizeDelta = new Vector2(1000f, 196f + Mathf.Clamp(games.Count, 1, 4) * 262f);
            Color navy = new Color(0.09f, 0.16f, 0.38f), clear = new Color(1f, 1f, 1f, 0f);
            for (int i = 0; i < games.Count && i < 4; i++)
            {
                StudioGame game = games[i];
                RectTransform row = UiKit.Place(UiKit.MakeRect("Game_" + game.Slug, _moreGamesBody), 0.5f, 1f, 0f, -18f - i * 262f, 900f, 240f);
                Image paper = UiKit.MakeImage(row, "Paper", UiKit.Rounded, Color.white);
                UiKit.Stretch(paper.rectTransform);
                var shadow = paper.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.02f, 0.10f, 0.34f, 0.30f);
                shadow.effectDistance = new Vector2(0f, -8f);
                Image icon = UiKit.MakeImage(row, "Icon", game.Icon, Color.white);
                icon.preserveAspect = true;
                icon.enabled = game.Icon != null;
                UiKit.Place(icon.rectTransform, 0f, 0.5f, 26f, 0f, 188f, 188f);
                Text name = UiPremium.Heading(row, game.LocalName, 50, navy, clear);
                UiKit.Place(name.rectTransform, 0f, 0.5f, 238f, 52f, 400f, 68f);
                name.alignment = TextAnchor.MiddleLeft;
                UiKit.OneLine(name, 50, 26);
                Text tagline = UiKit.MakeText(row, game.LocalTagline, 30, new Color(0.36f, 0.43f, 0.58f), TextAnchor.UpperLeft, FontStyle.Normal);
                UiKit.Place(tagline.rectTransform, 0f, 0.5f, 238f, -40f, 400f, 96f);
                tagline.resizeTextForBestFit = true;
                tagline.resizeTextMinSize = 20;
                tagline.resizeTextMaxSize = 30;
                Button get = Btn(row, "Get", Palette.UiGreen, () => OpenStore(game), 220f, 104f, 44);
                UiKit.Place((RectTransform)get.transform, 1f, 0.5f, -26f, 0f, 220f, 104f);
            }
        }

        /// <summary>On every fifth level the win screen offers one of the other games, a different one each time.</summary>
        private void ShowWinPromo(int levelId)
        {
            List<StudioGame> games = _app.MoreGames.Games;
            bool show = games.Count > 0 && levelId >= 5 && levelId % 5 == 0;
            _winPromo.gameObject.SetActive(show);
            if (!show) return;
            _winPromoGame = games[(levelId / 5) % games.Count];
            _winPromoIcon.sprite = _winPromoGame.Icon;
            _winPromoIcon.enabled = _winPromoGame.Icon != null;
            _winPromoText.text = Loc.F("Try {0} too", _winPromoGame.LocalName);
        }

        private void BuildLose()
        {
            // A station hall in a gold frame (Art/lose_frame, from MetroSort-Media/Gorseller/kart-cerceve.png): the
            // title hangs on a maroon plaque, the sad conductor stands in the light on the platform, a navy plaque
            // says how many riders are still waiting, and the offers sit on the plain lower half, which stretches.
            Image dim = UiKit.MakeImage(_root, "LevelFailed", null, new Color(0f, 0f, 0f, 0f), true);
            UiKit.Stretch(dim.rectTransform);
            Image shadeAll = UiKit.MakeImage(dim.transform, "Dim", null, new Color(0.02f, 0.03f, 0.12f, 0.86f));
            UiKit.Stretch(shadeAll.rectTransform, -400f, -400f, -400f, -400f);
            _lose = dim.gameObject;
            RectTransform stage = UiKit.Place(UiKit.MakeRect("Stage", dim.transform), 0.5f, 0.5f, 0f, 0f, 1000f, 1700f);
            _loseStage = stage;
            stage.gameObject.AddComponent<PopIn>();
            Color clear = new Color(1f, 1f, 1f, 0f);

            Sprite frame = UiKit.Art("lose_frame");
            _losePanel = UiKit.MakeImage(stage, "Panel", frame != null ? frame : UiPremium.Panel, Color.white, true);
            _losePanel.type = Image.Type.Sliced;
            // The frame is drawn at its own width, so only the plain lower half stretches with the rows.
            _losePanel.pixelsPerUnitMultiplier = frame != null ? frame.rect.width / LoseCardWidth : 0.8f;
            UiKit.Place(_losePanel.rectTransform, 0.5f, 0.5f, 0f, 0f, LoseCardWidth, 1400f);
            var panelShadow = _losePanel.gameObject.AddComponent<Shadow>();
            panelShadow.effectColor = new Color(0f, 0f, 0.05f, 0.5f);
            panelShadow.effectDistance = new Vector2(0f, -18f);
            Transform card = _losePanel.transform;

            // The title on the maroon plaque hanging from the two brass rods.
            Sprite plate = UiKit.Art("lose_title_plate");
            Image titlePlate = UiKit.MakeImage(card, "Title", plate != null ? plate : UiKit.ButtonSprite, plate != null ? Color.white : UiPremium.Red);
            titlePlate.preserveAspect = plate != null;
            FromTop(titlePlate.rectTransform, 0f, 222f, 640f, 136f);
            _loseTitle = UiPremium.Heading(titlePlate.transform, "", 58, new Color(1f, 0.95f, 0.86f), new Color(0.30f, 0.02f, 0.06f, 0.95f));
            UiKit.Stretch(_loseTitle.rectTransform, 80f, 14f, 80f, 10f);
            UiKit.OneLine(_loseTitle, 58, 28);
            _loseReason = UiPremium.Heading(card, "", 36, new Color(0.88f, 0.85f, 1f), new Color(0.08f, 0.04f, 0.22f, 0.9f));
            FromTop(_loseReason.rectTransform, 0f, 336f, 720f, 56f);
            UiKit.OneLine(_loseReason, 36, 22);

            // The conductor on the lit spot of the platform.
            Sprite sad = UiKit.Art("conductor_sad");
            if (sad != null)
            {
                Image guide = UiKit.MakeImage(card, "Conductor", sad, Color.white);
                guide.preserveAspect = true;
                FromTop(guide.rectTransform, 0f, 530f, 330f, 330f);
                guide.gameObject.AddComponent<Bob>().Height = 6f;
            }

            // How close it was, on the navy plaque: the count in gold, the words in white.
            Sprite infoArt = UiKit.Art("lose_info_plate");
            Image info = UiKit.MakeImage(card, "Left", infoArt != null ? infoArt : UiPremium.Pill, infoArt != null ? Color.white : new Color(0.08f, 0.15f, 0.36f, 0.95f));
            info.preserveAspect = infoArt != null;
            FromTop(info.rectTransform, 0f, 742f, 600f, 87f);
            _loseLeft = UiPremium.Heading(info.transform, "", 40, Color.white, new Color(0.02f, 0.05f, 0.18f, 0.95f));
            UiKit.Stretch(_loseLeft.rectTransform, 60f, 6f, 60f, 4f);
            UiKit.OneLine(_loseLeft, 40, 22);

            // The offer: one more platform, for coins (or one owned), and the same for a video below it. Plain
            // buttons with a thin gold rim, the parts set apart by fine dividers.
            _loseOffers = UiKit.MakeRect("Offers", card);
            FromTop(_loseOffers, 0f, LoseOffersTop + 136f, 800f, 272f);
            _loseContinue = Btn(_loseOffers, "Continue", Palette.UiGreen, () => _app.Game.UseExtraPlatform(), 800f, 150f, 58);
            UiKit.Place((RectTransform)_loseContinue.transform, 0.5f, 1f, 0f, 0f, 800f, 150f);
            _loseContinue.GetComponent<PressScale>().Breathe = 0.025f;
            if (!ArtButton(_loseContinue, "btn_green")) GoldRim(_loseContinue);
            Sprite platformArt = UiKit.Art("lose_platform");
            Image item = platformArt != null
                ? UiKit.MakeImage(_loseContinue.transform, "Platform", platformArt, Color.white)
                : UiKit.AddIcon(_loseContinue.transform, BoosterIcon(2), 120f);
            item.preserveAspect = true;
            UiKit.Place(item.rectTransform, 0f, 0.5f, 86f, 6f, 132f, 132f).pivot = new Vector2(0.5f, 0.5f);
            Divider(_loseContinue.transform, 166f, 92f);
            UiKit.Stretch(UiKit.LabelOf(_loseContinue).rectTransform, 176f, 14f, 262f, 8f);
            Divider(_loseContinue.transform, 800f - 252f, 92f);
            RectTransform price = UiKit.Place(UiKit.MakeRect("Price", _loseContinue.transform), 1f, 0.5f, -28f, 4f, 200f, 74f);
            Image chip = UiKit.MakeImage(price, "Chip", UiPremium.Pill, new Color(1f, 0.98f, 0.92f, 0.98f));
            UiKit.Stretch(chip.rectTransform);
            _losePriceCoin = UiKit.AddIcon(price, "coin", 56f, 0f, 0.5f, 14f, 0f).gameObject;
            _losePrice = UiPremium.Heading(price, "", 42, new Color(0.10f, 0.36f, 0.10f), clear);
            UiKit.Stretch(_losePrice.rectTransform, 66f, 2f, 14f, 2f);

            _loseAd = Btn(_loseOffers, "Watch: free continue", UiPremium.Orange, ContinueWithAd, 800f, 106f, 42);
            UiKit.Place((RectTransform)_loseAd.transform, 0.5f, 0f, 0f, 0f, 800f, 106f);
            if (!ArtButton(_loseAd, "btn_orange")) GoldRim(_loseAd);
            Image video = UiKit.MakeImage(_loseAd.transform, "Video", UiKit.Rounded, new Color(0.88f, 0.16f, 0.22f));
            UiKit.Place(video.rectTransform, 0f, 0.5f, 34f, 4f, 92f, 70f);
            var videoShadow = video.gameObject.AddComponent<Shadow>();
            videoShadow.effectColor = new Color(0.45f, 0.05f, 0.08f, 0.6f);
            videoShadow.effectDistance = new Vector2(0f, -4f);
            UiKit.AddIcon(video.transform, "play", 42f, 0.5f, 0.5f, 3f, 0f);
            Divider(_loseAd.transform, 152f, 66f);
            UiKit.Stretch(UiKit.LabelOf(_loseAd).rectTransform, 162f, 8f, 30f, 6f);

            // Last row: home as a round button, Try Again in blue with the life it costs set apart.
            _loseActions = UiKit.MakeRect("Actions", card);
            FromTop(_loseActions, 0f, 1170f, 800f, 120f);
            RectTransform actions = _loseActions;
            _loseHome = UiPremium.MakeRoundButton(actions, UiPremium.Round, UiPremium.Blue, () => { _app.Audio.Play(Sfx.Click); SpendLife(_app.GoToMenu); }, 116f);
            _loseHome.name = "Button_Home";
            UiKit.Place((RectTransform)_loseHome.transform, 0f, 0.5f, 4f, 0f, 116f, 116f);
            ArtRound(_loseHome);
            UiPremium.House(_loseHome.transform, 72f, HomeDoor);
            Button retry = Btn(actions, "Try Again", Palette.UiPrimary, () => SpendLife(RestartChecked), 642f, 112f, 48);
            _loseRetry = UiKit.Place((RectTransform)retry.transform, 1f, 0.5f, -4f, 0f, 642f, 112f);
            if (!ArtButton(retry, "btn_blue")) GoldRim(retry);
            UiKit.Stretch(UiKit.LabelOf(retry).rectTransform, 24f, 14f, 156f, 6f);
            LifeCostTag(retry.transform);
            _loseLifeTag = retry.transform.Find("LifeCost").gameObject;
            Divider(_loseLifeTag.transform, -16f, 66f);

            // The quiet note at the foot, between two fine gold lines.
            RectTransform note = UiKit.MakeRect("LifeNote", card);
            FromTop(note, 0f, 1275f, 820f, 44f);
            _loseLifeNote = note.gameObject;
            Text lifeNote = UiKit.MakeText(note, "Leaving the level also costs a life", 28, new Color(0.80f, 0.74f, 1f), TextAnchor.MiddleCenter, FontStyle.Normal);
            UiKit.Stretch(lifeNote.rectTransform);
            lifeNote.horizontalOverflow = HorizontalWrapMode.Overflow;
            float half = lifeNote.preferredWidth * 0.5f + 20f;
            foreach (float side in new[] { -1f, 1f })
            {
                Image line = UiKit.MakeImage(note, "Line", null, new Color(0.95f, 0.76f, 0.36f, 0.55f));
                UiKit.Place(line.rectTransform, 0.5f, 0.5f, side * (half + 50f), 0f, 100f, 3f).pivot = new Vector2(0.5f, 0.5f);
            }
            dim.gameObject.SetActive(false);
        }

        // The lose card: its width, and where the offers start below its top edge.
        private const float LoseCardWidth = 960f, LoseOffersTop = 820f;
        private RectTransform _loseStage;

        /// <summary>Places a child of the lose card by its centre, measured down from the card's top edge.</summary>
        private static void FromTop(RectTransform rt, float x, float yFromTop, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, -yFromTop);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static readonly Color RimGold = new Color(0.98f, 0.78f, 0.34f);

        /// <summary>A thin gold rim around a button: the button's own shape, a little bigger, just behind it.</summary>
        private static void GoldRim(Button button)
        {
            var face = (Image)button.targetGraphic;
            var rt = (RectTransform)button.transform;
            Image rim = UiKit.MakeImage(rt.parent, button.name + "Rim", face.sprite, RimGold);
            rim.type = face.type;
            rim.pixelsPerUnitMultiplier = face.pixelsPerUnitMultiplier;
            RectTransform r = rim.rectTransform;
            r.anchorMin = rt.anchorMin; r.anchorMax = rt.anchorMax; r.pivot = rt.pivot;
            r.anchoredPosition = rt.anchoredPosition + new Vector2((rt.pivot.x - 0.5f) * 12f, (rt.pivot.y - 0.5f) * 12f);
            r.sizeDelta = rt.sizeDelta + new Vector2(12f, 12f);
            r.SetSiblingIndex(rt.GetSiblingIndex());
            // The rim follows the button when it is shown, hidden or pressed.
            button.gameObject.AddComponent<FollowRim>().Rim = r;
        }

        /// <summary>A fine light line splitting a button into its parts, x from the button's left edge.</summary>
        private static void Divider(Transform parent, float x, float height)
        {
            Image line = UiKit.MakeImage(parent, "Divider", null, new Color(1f, 1f, 1f, 0.32f));
            UiKit.Place(line.rectTransform, 0f, 0.5f, x, 4f, 3f, height);
        }

        /// <summary>The lose card's entrance: a small shake as it lands, then the offers pop in.</summary>
        private IEnumerator LoseIntro()
        {
            Transform offer = _loseOffers;
            offer.localScale = Vector3.zero;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                _loseStage.anchoredPosition = new Vector2(Mathf.Sin(t * Mathf.PI * 7f) * 12f * (1f - t), 0f);
                yield return null;
            }
            _loseStage.anchoredPosition = Vector2.zero;
            yield return new WaitForSecondsRealtime(0.15f);
            _app.Audio.Play(Sfx.Booster);
            yield return PopUp(offer, 0.3f);
        }

        /// <summary>A rewarded video pays for the extra platform, which is then used straight away.</summary>
        private void ContinueWithAd()
        {
            _app.Services.AdsCoordinator.RequestRewarded(() => _app.Services.Boosters.Grant(BoosterType.ExtraPlatform, 1), ok =>
            {
                if (ok) _app.Game.UseExtraPlatform();
                else Toast("No ad available right now");
            });
        }

        private void BuildToast()
        {
            Image toast = UiKit.MakeImage(_root, "Toast", UiKit.Rounded, new Color(0.13f, 0.16f, 0.24f, 0.94f));
            UiKit.Place(toast.rectTransform, 0.5f, 0f, 0f, 330f, 900f, 90f);
            _toastText = UiKit.MakeText(toast.transform, "", 36, Color.white);
            UiKit.Stretch(_toastText.rectTransform, 24f, 6f, 24f, 6f);
            _toastText.resizeTextForBestFit = true;
            _toastText.resizeTextMinSize = 20;
            _toastText.resizeTextMaxSize = 36;
            _toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            _toastGroup.interactable = false;
        }

        // ------------------------------------------------------------------ state

        private void OnStateChanged(AppState state)
        {
            bool inLevel = state != AppState.Menu && state != AppState.Boot;
            _menu.SetActive(state == AppState.Menu);
            if (_menuBackdrop != null) _menuBackdrop.SetActive(state == AppState.Menu);
            // The win screen has its own coin counter and home button; the level's bar would only show through.
            _hud.SetActive(inLevel && state != AppState.LevelComplete);
            _win.SetActive(state == AppState.LevelComplete);
            _lose.SetActive(state == AppState.LevelFailed);
            if (state == AppState.Playing || (state != AppState.Paused && _settingsInGame)) _settings.SetActive(false);
            if (state != AppState.Menu)
            {
                _shop.SetActive(false);
                _levels.SetActive(false);
            }
            _labelLayer.gameObject.SetActive(inLevel);
            if (state != AppState.Paused && _pause != null && _pause.activeSelf) _pause.SetActive(false);
            if (state != AppState.Playing && state != AppState.Paused && _intro != null)
            {
                Destroy(_intro);
                _intro = null;
            }
            Refresh();
            // Back on the menu, the starter offer shows the first time it is due.
            if (state == AppState.Menu) OpenStarterOfferIfDue(null);
        }

        /// <summary>Re-reads everything shown on screen. Cheap enough to call on any change.</summary>
        public void Refresh()
        {
            if (_app == null || _menu == null) return;
            // The conductor pops up with a bright idea whenever a hint has just been found.
            bool hinting = _app.Game != null && _app.Game.HasHint;
            if (hinting && !_hadHint) MascotPop("idea");
            _hadHint = hinting;
            GameServices s = _app.Services;
            string coins = Loc.Number(_coinDisplay >= 0 ? _coinDisplay : s.Economy.Coins);
            _menuCoins.text = coins;
            _hudCoins.text = coins;
            _shopCoins.text = coins;
            if (_winBank != null) _winBank.text = coins;

            int current = _app.CurrentLevelId;
            LevelData next = s.Levels.Get(current);
            // Hard levels say so before you start: the label names it and the Play button turns red (purple for
            // Super Hard), as players of the genre expect.
            if (next.Tier > 0)
            {
                _menuLevel.text = Loc.F("Level {0}  -  {1}", next.Id, Loc.T(next.Tier >= 2 ? "Super Hard Level" : "Hard Level"));
                // Light shades read on the navy plaque.
                _menuLevel.color = next.Tier >= 2 ? new Color(0.88f, 0.76f, 1f) : new Color(1f, 0.62f, 0.58f);
            }
            else
            {
                _menuLevel.text = Loc.F("Level {0}  -  {1}", next.Id, Loc.LevelName(next.Name));
                _menuLevel.color = Color.white;
            }
            // The painted Play button changes face for hard levels: orange for Hard, blue for Super Hard.
            if (_playButton != null && !ArtButton(_playButton, next.Tier >= 2 ? "btn_blue" : (next.Tier == 1 ? "btn_orange" : "btn_green")))
                TintButton(_playButton, next.Tier >= 2 ? SuperPurple : (next.Tier == 1 ? HardRed : Palette.UiGreen));
            RefreshDaily();
            RefreshLives();

            for (int i = 0; i < 4; i++)
            {
                var type = (BoosterType)i;
                int count = s.Boosters.Count(type);
                // Owned charges are counted on the red badge; when none are left a green plus and the coin price
                // show, so paid use is never a surprise.
                _boosterBadges[i].text = count > 0 ? count.ToString() : "+";
                _boosterBadgeDots[i].color = count > 0 ? BadgeRed : BadgeGreen;
                _boosterPriceRows[i].SetActive(count <= 0);
                _boosterPrices[i].text = Loc.Number(s.Boosters.Cost(type));
                _shopBoosterCounts[i].text = count.ToString();
            }
            UiKit.LabelOf(_removeAdsButton).text = s.Store.AdsRemoved ? Loc.T("Done") : StoreCatalog.Find(StoreCatalog.RemoveAds).PriceLabel;
            foreach (KeyValuePair<string, Button> pb in _priceButtons)
            {
                // "id#popup": a second button for the same product (the starter offer's popup)
                StoreProduct product = StoreCatalog.Find(pb.Key.Split('#')[0]);
                if (product != null) UiKit.LabelOf(pb.Value).text = product.PriceLabel;
            }
            _removeAdsButton.interactable = !s.Store.AdsRemoved;

            GameController game = _app.Game;
            if (game.Board == null) { RefreshSchedule(null); return; }
            BoardState state = game.Board.State;
            _hudTitle.text = Loc.F("Level {0}", game.Level.Id);
            RefreshSchedule(state);
            // A new level, a restart or an undo shows the true count at once; boarding catches up as riders land.
            bool newBoard = !ReferenceEquals(game.Board, _progressBoard);
            if (_boardedShown < 0 || state.Boarded < _boardedShown || newBoard) _boardedShown = state.Boarded;
            if (state.Boarded != _boardedTarget) _boardedChanged = Time.unscaledTime;
            _boardedTarget = state.Boarded;
            _progressBoard = game.Board;
            _progressState = state;
            ShowProgress();
            if (newBoard && _app.States.Current == AppState.Playing) ShowLevelIntro(game.Level.Id, state);

            bool playing = _app.States.Current == AppState.Playing && !game.IsThinking;
            _boosterButtons[0].interactable = playing && game.Board.CanUndo && !_app.Tutorial.IsGuiding;
            _boosterButtons[1].interactable = playing;
            _boosterButtons[2].interactable = playing && game.Board.CanAddExtraPlatform;
            _boosterButtons[3].interactable = playing && !_app.Tutorial.IsGuiding;
            for (int i = 0; i < 4; i++) _boosterGroups[i].alpha = _boosterButtons[i].interactable ? 1f : 0.55f;

            int undoCount = s.Boosters.Count(BoosterType.Undo), platformCount = s.Boosters.Count(BoosterType.ExtraPlatform);
            bool canContinue = game.Board.LoseReason == LoseReason.Deadlock && game.Board.CanAddExtraPlatform;
            bool canWatch = canContinue && s.AdsCoordinator.IsRewardedReady;
            _loseOffers.gameObject.SetActive(canContinue);
            _losePrice.text = platformCount > 0 ? "x" + platformCount : Loc.Number(s.Boosters.Cost(BoosterType.ExtraPlatform));
            _losePriceCoin.SetActive(platformCount <= 0);
            UiKit.Stretch(_losePrice.rectTransform, platformCount > 0 ? 14f : 58f, 2f, 14f, 2f);
            _loseAd.gameObject.SetActive(canWatch);
            // Without offers the quieter row moves up under the riders' count.
            float actionsY = canContinue ? (canWatch ? 1170f : 1050f) : 880f;
            FromTop(_loseActions, 0f, actionsY, 800f, 120f);
            // Without the undo button Try Again takes its place in the row.
            _loseRetry.sizeDelta = new Vector2(642f, 112f);
            // The early levels cost no life, so they say nothing about one.
            bool freeLevel = s.Lives.IsFreeLevel(game.Level != null ? game.Level.Id : 0);
            _loseLifeTag.SetActive(!freeLevel);
            _loseLifeNote.SetActive(!freeLevel);
            FromTop((RectTransform)_loseLifeNote.transform, 0f, actionsY + 105f, 820f, 44f);
            // The card's plain lower half stretches to end under the last row, clear of the medallion at its foot.
            float height = actionsY + (freeLevel ? 250f : 305f);
            UiKit.Place(_losePanel.rectTransform, 0.5f, 0.5f, 0f, 0f, LoseCardWidth, Mathf.Max(height, 1000f));
            _loseLeft.text = Loc.F("{0} passengers left!", "<color=#FFD54A>" + Mathf.Max(0, game.Board.State.Total - game.Board.State.Boarded) + "</color>");
        }

        private void ApplySettings()
        {
            SaveData data = _app.Services.Save.Data;
            GameSettings.AssistedMode = data.AssistedMode;
            GameSettings.Vibration = data.Vibration;
            foreach (SettingToggle t in _settingToggles)
            {
                bool on = t.Key == "Sound" ? data.SfxVolume > 0.01f : t.Key == "Music" ? data.MusicVolume > 0.01f
                    : t.Key == "Vibration" ? data.Vibration : data.AssistedMode;
                t.State.text = Loc.T(on ? "ON" : "OFF");
                t.State.color = on ? UiPremium.Green : UiPremium.Red;
                ((Image)t.Round.targetGraphic).color = on ? UiPremium.Gold : new Color(0.62f, 0.66f, 0.74f);
            }
            _app.Services.Save.Save();
        }

        // ------------------------------------------------------------------ actions

        /// <summary>Play opens the level map on the player's line; its "Level N" button (or a station) starts a level.</summary>
        private void OnPlay() { OpenLevels(); }

        private void OnPause()
        {
            // Pausing is refused once the final move is in: the win/fail screen is about to appear.
            if (_app.States.Current != AppState.Playing || _app.Game.Board == null || _app.Game.Board.Status != GameStatus.Playing) return;
            _app.States.Set(AppState.Paused);
            OpenPause();
        }

        public void OpenSettings(bool inGame)
        {
            _settingsInGame = inGame;
            // Resume, restart and menu live on the pause card now; settings is only settings.
            _settingsGameRow.SetActive(false);
            var panel = (RectTransform)_settings.transform.Find("Panel");
            // On the menu the panel also holds restore and privacy.
            if (panel != null) panel.sizeDelta = new Vector2(940f, inGame ? _settingsGameHeight : _settingsMenuHeight);
            _restoreButton.gameObject.SetActive(!inGame);
            _linksRow.SetActive(!inGame);
            bool privacy = _app.Services.Ads.PrivacyOptionsRequired || !string.IsNullOrEmpty(PrivacyPage);
            _privacyButton.gameObject.SetActive(privacy);
            SaveData data = _app.Services.Save.Data;
            ApplySettings();
            _settings.SetActive(true);
        }

        private void CloseSettings()
        {
            _settings.SetActive(false);
            _app.Services.Save.Save();
            // Opened from the pause card: back to it, the level stays paused.
            if (_settingsInGame && _app.States.Current == AppState.Paused) OpenPause();
        }

        // ------------------------------------------------------------------ pause card

        private void BuildPause()
        {
            // The same station card as the win and lose screens (Art/lose_frame): the title on the maroon plaque,
            // the conductor waving on the platform, the boarded count on the navy plaque, then the painted buttons.
            Image dim = UiKit.MakeImage(_root, "Paused", null, new Color(0f, 0f, 0f, 0f), true);
            UiKit.Stretch(dim.rectTransform);
            Image shade = UiKit.MakeImage(dim.transform, "Shade", null, new Color(0.02f, 0.03f, 0.12f, 0.80f));
            UiKit.Stretch(shade.rectTransform, -400f, -400f, -400f, -400f);
            _pause = dim.gameObject;
            Sprite frame = UiKit.Art("lose_frame");
            Image panel = UiKit.MakeImage(dim.transform, "Panel", frame != null ? frame : UiPremium.Panel, Color.white, true);
            panel.type = Image.Type.Sliced;
            panel.pixelsPerUnitMultiplier = frame != null ? frame.rect.width / LoseCardWidth : 0.8f;
            UiKit.Place(panel.rectTransform, 0.5f, 0.5f, 0f, 0f, LoseCardWidth, 1440f);
            panel.gameObject.AddComponent<PopIn>();
            var panelShadow = panel.gameObject.AddComponent<Shadow>();
            panelShadow.effectColor = new Color(0f, 0f, 0.05f, 0.5f);
            panelShadow.effectDistance = new Vector2(0f, -18f);
            Transform card = panel.transform;

            Sprite plate = UiKit.Art("lose_title_plate");
            Image titlePlate = UiKit.MakeImage(card, "Title", plate != null ? plate : UiKit.ButtonSprite, plate != null ? Color.white : UiPremium.Red);
            titlePlate.preserveAspect = plate != null;
            FromTop(titlePlate.rectTransform, 0f, 222f, 640f, 136f);
            Text title = UiPremium.Heading(titlePlate.transform, "Paused", 58, new Color(1f, 0.95f, 0.86f), new Color(0.30f, 0.02f, 0.06f, 0.95f));
            UiKit.Stretch(title.rectTransform, 80f, 14f, 80f, 10f);
            UiKit.OneLine(title, 58, 28);
            Button close = UiPremium.MakeRoundButton(card, UiPremium.Close, Color.white, () => { _app.Audio.Play(Sfx.Click); ResumeFromPause(); }, 104f);
            FromTop((RectTransform)close.transform, 400f, 128f, 104f, 104f);
            close.name = "Button_Close";

            _pauseLevel = UiPremium.Heading(card, "", 52, Color.white, new Color(0.08f, 0.04f, 0.22f, 0.95f));
            FromTop(_pauseLevel.rectTransform, 0f, 340f, 720f, 66f);
            Sprite wave = UiKit.Art("conductor_wave");
            if (wave != null)
            {
                Image guide = UiKit.MakeImage(card, "Conductor", wave, Color.white);
                guide.preserveAspect = true;
                FromTop(guide.rectTransform, 0f, 560f, 300f, 300f);
                guide.gameObject.AddComponent<Bob>().Height = 6f;
            }
            Sprite infoArt = UiKit.Art("lose_info_plate");
            Image info = UiKit.MakeImage(card, "Progress", infoArt != null ? infoArt : UiPremium.Pill, infoArt != null ? Color.white : new Color(0.08f, 0.15f, 0.36f, 0.95f));
            info.preserveAspect = infoArt != null;
            FromTop(info.rectTransform, 0f, 752f, 560f, 81f);
            _pauseProgress = UiPremium.Heading(info.transform, "", 38, Color.white, new Color(0.02f, 0.05f, 0.18f, 0.95f));
            UiKit.Stretch(_pauseProgress.rectTransform, 60f, 6f, 60f, 4f);
            UiKit.OneLine(_pauseProgress, 38, 22);

            Button resume = Btn(card, "Resume", Palette.UiGreen, ResumeFromPause, 800f, 150f, 62);
            FromTop((RectTransform)resume.transform, 0f, 900f, 800f, 150f);
            if (!ArtButton(resume, "btn_green")) GoldRim(resume);
            resume.GetComponent<PressScale>().Breathe = 0.025f;
            Button restart = Btn(card, "Restart", UiPremium.Orange, () => { _pause.SetActive(false); LeaveLevel(RestartChecked); }, 392f, 112f, 42);
            FromTop((RectTransform)restart.transform, -204f, 1056f, 392f, 112f);
            if (!ArtButton(restart, "btn_orange")) GoldRim(restart);
            Button menu = Btn(card, "Menu", Palette.UiPrimary, () => { _pause.SetActive(false); LeaveLevel(_app.GoToMenu); }, 392f, 112f, 42);
            FromTop((RectTransform)menu.transform, 204f, 1056f, 392f, 112f);
            if (!ArtButton(menu, "btn_blue")) GoldRim(menu);

            // Quick toggles: music, sound, and the full settings.
            _pauseMusic = PauseToggle(card, "icon_music", -170f, ToggleMusic);
            _pauseSound = PauseToggle(card, "icon_sound", 0f, ToggleSound);
            Button gear = UiPremium.MakeRoundButton(card, UiPremium.Round, UiPremium.Blue, () =>
            {
                _app.Audio.Play(Sfx.Click);
                _pause.SetActive(false);
                OpenSettings(true);
            }, 124f);
            FromTop((RectTransform)gear.transform, 170f, 1200f, 124f, 124f);
            ArtRound(gear);
            UiKit.AddIcon(gear.transform, "gear", 80f, 0.5f, 0.5f, 0f, 3f);
            dim.gameObject.SetActive(false);
        }

        private Button PauseToggle(Transform card, string icon, float x, Action onClick)
        {
            Button b = UiPremium.MakeRoundButton(card, UiPremium.Round, UiPremium.Blue, () => onClick(), 124f);
            FromTop((RectTransform)b.transform, x, 1200f, 124f, 124f);
            ArtRound(b);
            if (UiKit.Art(icon) != null) UiKit.AddIcon(b.transform, icon, 88f, 0.5f, 0.5f, 0f, 3f);
            return b;
        }

        private void OpenPause()
        {
            GameController game = _app.Game;
            if (game.Level != null) _pauseLevel.text = Loc.F("Level {0}", game.Level.Id);
            if (game.Board != null) _pauseProgress.text = Loc.F("Boarded {0} / {1}", game.Board.State.Boarded, game.Board.State.Total);
            RefreshPauseToggles();
            _pause.SetActive(true);
        }

        private void ResumeFromPause()
        {
            _pause.SetActive(false);
            if (_app.States.Current == AppState.Paused) _app.States.Set(AppState.Playing);
        }

        private void ToggleMusic()
        {
            _app.Audio.Play(Sfx.Click);
            SaveData d = _app.Services.Save.Data;
            if (d.MusicVolume > 0.01f) { _musicBeforeMute = d.MusicVolume; d.MusicVolume = 0f; }
            else d.MusicVolume = _musicBeforeMute > 0.01f ? _musicBeforeMute : 0.6f;
            _app.Audio.MusicVolume = d.MusicVolume;
            _app.Services.Save.Save();
            RefreshPauseToggles();
        }

        private void ToggleSound()
        {
            SaveData d = _app.Services.Save.Data;
            if (d.SfxVolume > 0.01f) { _soundBeforeMute = d.SfxVolume; d.SfxVolume = 0f; }
            else d.SfxVolume = _soundBeforeMute > 0.01f ? _soundBeforeMute : 0.9f;
            _app.Audio.SfxVolume = d.SfxVolume;
            _app.Audio.Play(Sfx.Click);
            _app.Services.Save.Save();
            RefreshPauseToggles();
        }

        /// <summary>A muted toggle turns grey with a dimmed icon.</summary>
        private void RefreshPauseToggles()
        {
            SaveData d = _app.Services.Save.Data;
            SetToggleLook(_pauseMusic, d.MusicVolume > 0.01f);
            SetToggleLook(_pauseSound, d.SfxVolume > 0.01f);
        }

        private static void SetToggleLook(Button b, bool on)
        {
            var face = (Image)b.targetGraphic;
            // A painted face keeps its own blue; a plain one is tinted. Off greys either.
            bool painted = face.sprite != null && face.sprite == UiKit.Art("btn_round");
            face.color = on ? (painted ? Color.white : UiPremium.Blue) : new Color(0.55f, 0.60f, 0.70f);
            foreach (Image icon in b.GetComponentsInChildren<Image>(true))
                if (icon != b.targetGraphic) icon.color = new Color(1f, 1f, 1f, on ? 1f : 0.45f);
        }

        private void OpenShop()
        {
            _app.Services.Analytics.Track(AnalyticsEvents.ShopOpened, new Dictionary<string, object> { { "coins", _app.Services.Economy.Coins } });
            // Seen here first, the starter offer's 48 hours start now (its popup then never comes).
            if (_app.Services.Store.TryStartStarterOffer(Now()))
                _app.Services.Analytics.Track(AnalyticsEvents.StarterOfferShown, new Dictionary<string, object> { { "level", _app.Services.Save.Data.HighestUnlocked } });
            Refresh();
            RefreshStarter();
            LayoutShop();
            _shop.SetActive(true);
        }

        public void OpenLevels()
        {
            // Open on the page that contains the level the player is on.
            // Shown first, so the map is laid out against the real width of the screen.
            _levels.SetActive(true);
            ShowLevelsPage((_app.CurrentLevelId - 1) / LevelsPerPage);
        }

        // Painted level maps (made from MetroSort-Media/Gorseller/harita-Na.png and -Nb.png): map_Na holds a line's
        // lower ten stations and map_Nb the upper ten, and Resources/Art/map_spots.json gives each platform's centre
        // in image pixels (y down). Lines without their own pair reuse the first one.
        private const float MapSeamOverlap = 0f;      // the joint bands are trimmed in the art itself (harita-Na/b)
        // Map that runs on under the bottom buttons and the top ribbon of the full-screen map.
        private const float MapBottomPad = 380f, MapTopPad = 300f;
        private static Dictionary<string, List<Vector2>> _mapSpots;
        private static readonly Dictionary<string, float> _mapOverlap = new Dictionary<string, float>();

        private static List<Vector2> MapSpots(string name)
        {
            if (_mapSpots == null)
            {
                _mapSpots = new Dictionary<string, List<Vector2>>();
                TextAsset file = Resources.Load<TextAsset>("Art/map_spots");
                Dictionary<string, object> root = file != null ? JsonRead.AsDict(MiniJson.Parse(file.text)) : null;
                if (root != null)
                    foreach (KeyValuePair<string, object> kv in root)
                    {
                        var spots = new List<Vector2>();
                        foreach (object o in JsonRead.List(JsonRead.AsDict(kv.Value), "spots"))
                        {
                            var xy = o as List<object>;
                            if (xy != null && xy.Count >= 2) spots.Add(new Vector2(Convert.ToSingle(xy[0]), Convert.ToSingle(xy[1])));
                        }
                        _mapSpots[kv.Key] = spots;
                        // Pixels of the upper picture that overlap the lower one (its bottom edge fades out there).
                        object overlap;
                        if (JsonRead.AsDict(kv.Value).TryGetValue("overlap", out overlap) && overlap != null)
                            _mapOverlap[kv.Key] = Convert.ToSingle(overlap);
                    }
            }
            List<Vector2> found;
            return _mapSpots.TryGetValue(name, out found) ? found : null;
        }

        // Lines with a painted map of their own (map_<page>a/b); the others borrow one of these in turn.
        private const int OwnMaps = 10;

        // The tint a borrowed map takes on each line, so it reads as that line's place: grey-blue mist, night blue,
        // polar white, desert sand and so on (white for none). Index = line.
        private static readonly Color[] MapTints =
        {
            Color.white, Color.white, Color.white, Color.white, Color.white,
            new Color(0.86f, 0.90f, 0.96f), new Color(0.62f, 0.66f, 0.88f), new Color(1.00f, 0.95f, 0.86f), new Color(0.88f, 0.95f, 1.00f), Color.white,
            new Color(0.90f, 1.00f, 1.00f), new Color(1.00f, 0.90f, 0.74f), new Color(0.90f, 1.00f, 0.94f), new Color(0.94f, 1.00f, 0.84f), new Color(1.00f, 0.92f, 1.00f),
            new Color(0.88f, 0.97f, 1.00f), new Color(1.00f, 0.84f, 0.74f), new Color(0.90f, 1.00f, 0.95f), new Color(0.80f, 0.95f, 0.95f), new Color(1.00f, 0.93f, 0.76f),
            new Color(1.00f, 0.86f, 0.86f), new Color(0.86f, 1.00f, 0.88f), new Color(0.86f, 0.90f, 1.00f), new Color(1.00f, 0.90f, 0.70f), new Color(1.00f, 0.98f, 0.92f),
            new Color(0.86f, 0.92f, 1.00f), new Color(1.00f, 0.95f, 0.85f), new Color(1.00f, 0.92f, 0.90f), new Color(1.00f, 0.90f, 0.80f), new Color(0.80f, 0.82f, 0.95f),
            new Color(0.95f, 1.00f, 0.95f), new Color(1.00f, 1.00f, 0.90f), new Color(1.00f, 0.85f, 0.70f), new Color(0.88f, 0.93f, 1.00f), new Color(1.00f, 0.90f, 0.97f)
        };

        /// <summary>
        /// The painted pair for a line (lower, upper), or false when there is none to use. A line without its own
        /// pair borrows one of the first lines' in turn, mirrored every other round and tinted to its theme, so two
        /// lines in a row never look the same.
        /// </summary>
        private static bool PaintedMap(int page, out Sprite lower, out Sprite upper, out List<Vector2> lowSpots, out List<Vector2> highSpots,
            out bool mirror, out Color tint)
        {
            bool own = UiKit.Art("map_" + page + "a") != null;
            mirror = !own && (page / OwnMaps) % 2 == 1;
            tint = own ? Color.white : MapTints[Mathf.Clamp(page, 0, MapTints.Length - 1)];
            foreach (int theme in new[] { own ? page : page % OwnMaps, 1 })
            {
                lower = UiKit.Art("map_" + theme + "a");
                upper = UiKit.Art("map_" + theme + "b");
                lowSpots = MapSpots("map_" + theme + "a");
                highSpots = MapSpots("map_" + theme + "b");
                if (lower != null && upper != null && lowSpots != null && highSpots != null && lowSpots.Count + highSpots.Count >= LevelsPerPage) return true;
            }
            lower = upper = null;
            lowSpots = highSpots = null;
            return false;
        }

        /// <summary>Stations on a painted map: the number sits on the painted platform itself.</summary>
        private RectTransform PaintedStations(int first, int last, Sprite lower, Sprite upper, List<Vector2> lowSpots, List<Vector2> highSpots,
            bool mirror, Color tint)
        {
            float flip = mirror ? -1f : 1f;
            GameServices s = _app.Services;
            Canvas.ForceUpdateCanvases();
            float width = ((RectTransform)_levelsScroll.viewport).rect.width;
            float scale = width / lower.rect.width;
            float overlapPx;
            if (!_mapOverlap.TryGetValue(upper.name, out overlapPx)) overlapPx = MapSeamOverlap;
            float imgH = lower.rect.height * scale, overlap = overlapPx * scale;
            // The map runs on under the Play button and the ribbon, so the first and last stations can scroll clear of
            // them: the lower picture is repeated, mirrored, below the map and the upper one above it.
            float pad = MapBottomPad, upperY = pad + imgH - overlap, upperH = upper.rect.height * scale;
            _levelsGrid.sizeDelta = new Vector2(0f, upperY + upperH + MapTopPad);
            Image under = UiKit.MakeImage(_levelsGrid, "MapUnder", lower, tint);
            UiKit.Place(under.rectTransform, 0.5f, 0f, 0f, pad, width, imgH).localScale = new Vector3(flip, -1f, 1f);
            Image over = UiKit.MakeImage(_levelsGrid, "MapOver", upper, tint);
            UiKit.Place(over.rectTransform, 0.5f, 0f, 0f, upperY + upperH * 2f, width, upperH).localScale = new Vector3(flip, -1f, 1f);
            Image low = UiKit.MakeImage(_levelsGrid, "MapLower", lower, tint);
            UiKit.Place(low.rectTransform, 0.5f, 0f, 0f, pad, width, imgH).localScale = new Vector3(flip, 1f, 1f);
            Image high = UiKit.MakeImage(_levelsGrid, "MapUpper", upper, tint);
            UiKit.Place(high.rectTransform, 0.5f, 0f, 0f, upperY, width, upperH).localScale = new Vector3(flip, 1f, 1f);
            int current = _app.CurrentLevelId;
            RectTransform here = null;
            float disc = 84f * scale;
            // A painted map may hold a few more stops than the line has levels: they preview the next line's first
            // levels (locked until reached), as level maps usually show what comes next.
            int lastShown = Mathf.Min(s.Levels.Count, first + lowSpots.Count + highSpots.Count - 1);
            for (int id = first; id <= lastShown; id++)
            {
                int index = id - first, levelId = id;
                Vector2 px = index < lowSpots.Count ? lowSpots[index] : highSpots[index - lowSpots.Count];
                Sprite art = index < lowSpots.Count ? lower : upper;
                float baseY = index < lowSpots.Count ? pad : upperY;
                var at = new Vector2(flip * (px.x - art.rect.width * 0.5f) * scale, baseY + (art.rect.height - px.y) * scale);
                bool unlocked = s.Progression.IsUnlocked(id);
                bool isHere = id == current;
                int tier = s.Levels.Get(id).Tier;
                RectTransform spot = UiKit.Place(UiKit.MakeRect("Station" + id, _levelsGrid), 0.5f, 0f, at.x, at.y - disc * 0.5f, disc, disc);
                Color face = !unlocked ? new Color(0.36f, 0.40f, 0.48f, 0.82f)
                    : (isHere ? UiPremium.Gold : (tier >= 2 ? new Color(0.62f, 0.40f, 0.92f, 0.92f) : (tier == 1 ? new Color(0.92f, 0.34f, 0.36f, 0.92f) : new Color(1f, 1f, 1f, 0f))));
                Button b = UiPremium.MakeRoundButton(spot, UiPremium.Round, face, () =>
                {
                    _app.Audio.Play(Sfx.Click);
                    StartLevelChecked(levelId);
                }, disc * 0.86f);
                UiKit.Place((RectTransform)b.transform, 0.5f, 0.5f, 0f, 0f, disc * 0.86f, disc * 0.86f);
                b.interactable = unlocked;
                if (!unlocked || face.a < 0.01f) b.GetComponent<Shadow>().enabled = false;
                if (!unlocked)
                {
                    UiKit.AddIcon(b.transform, "lock", disc * 0.46f, 0.5f, 0.5f, 0f, 3f);
                    continue;
                }
                bool light = isHere || tier > 0;
                Text number = UiPremium.Heading(b.transform, id.ToString(), isHere ? 50 : 44, light ? Color.white : UiPremium.DeepBlue,
                    light ? new Color(0.40f, 0.18f, 0.02f, 0.95f) : new Color(1f, 1f, 1f, 0.85f));
                UiKit.Stretch(number.rectTransform, 2f, 6f, 2f, 0f);
                number.resizeTextForBestFit = true;
                number.resizeTextMinSize = 22;
                number.resizeTextMaxSize = isHere ? 50 : 44;
                int stars = s.Progression.GetStars(id);
                for (int k = 0; k < 3; k++)
                    UiKit.AddIcon(spot, k < stars ? "star" : "star_off", 40f, 0.5f, 0f, (k - 1) * 36f, -18f + (k == 1 ? -5f : 0f));
                if (isHere)
                {
                    here = spot;
                    // The player's station stays still: its gold face and the waving conductor mark it.
                    Sprite wave = UiKit.Art("conductor_wave");
                    if (wave != null)
                    {
                        Image guide = UiKit.MakeImage(spot, "Conductor", wave, Color.white);
                        guide.preserveAspect = true;
                        UiKit.Place(guide.rectTransform, 0.5f, 0.5f, at.x > 0f ? -150f : 150f, 70f, 200f, 200f);
                    }
                }
            }
            return here;
        }

        private void ShowLevelsPage(int page)
        {
            GameServices s = _app.Services;
            int count = s.Levels.Count;
            int pages = Mathf.Max(1, (count + LevelsPerPage - 1) / LevelsPerPage);
            _levelsPage = Mathf.Clamp(page, 0, pages - 1);
            for (int i = _levelsGrid.childCount - 1; i >= 0; i--) Destroy(_levelsGrid.GetChild(i).gameObject);
            int first = _levelsPage * LevelsPerPage + 1;
            int last = Mathf.Min(count, first + LevelsPerPage - 1);
            Color line = Palette.Lines[_levelsPage % Palette.Lines.Length];
            int current = _app.CurrentLevelId;
            Canvas.ForceUpdateCanvases();
            FitLevelsToScreen();
            Sprite lowerArt, upperArt;
            List<Vector2> lowSpots, highSpots;
            bool mapMirror;
            Color mapTint;
            bool painted = PaintedMap(_levelsPage, out lowerArt, out upperArt, out lowSpots, out highSpots, out mapMirror, out mapTint);
            RectTransform here = painted ? PaintedStations(first, last, lowerArt, upperArt, lowSpots, highSpots, mapMirror, mapTint) : null;
            if (!painted) _levelsGrid.sizeDelta = new Vector2(0f, MapFoot * 2f + (last - first) * MapStep + 120f);

            // Track first, under the stations: dots along the path, in the line's colour where it is open.
            RectTransform track = UiKit.Stretch(UiKit.MakeRect("Track", _levelsGrid));
            for (int i = 0; !painted && i + first < last; i++)
            {
                Vector2 a = MapSpot(i), b = MapSpot(i + 1);
                bool done = s.Progression.IsUnlocked(first + i + 1);
                const int Dots = 6;
                for (int k = 1; k < Dots; k++)
                {
                    float t = k / (float)Dots;
                    Vector2 at = Vector2.Lerp(a, b, t);
                    at.x = Mathf.Sin((i + t) * 0.85f) * 270f;
                    Image dot = UiKit.MakeImage(track, "Dot", UiPremium.Round, Color.white);
                    UiKit.Place(dot.rectTransform, 0.5f, 0f, at.x, at.y - 15f, 30f, 30f);
                    Image core = UiKit.MakeImage(dot.transform, "Core", UiPremium.Round, done ? line : new Color(0.55f, 0.62f, 0.74f));
                    UiKit.Stretch(core.rectTransform, 5f, 5f, 5f, 5f);
                }
            }

            for (int id = first; !painted && id <= last; id++)
            {
                int levelId = id;
                Vector2 at = MapSpot(id - first);
                bool unlocked = s.Progression.IsUnlocked(id);
                int stars = s.Progression.GetStars(id);
                bool isHere = id == current;
                float size = isHere ? 150f : 124f;
                int tier = s.Levels.Get(id).Tier;
                Color fill = !unlocked ? new Color(0.62f, 0.66f, 0.74f) : (isHere ? UiPremium.Gold : (tier >= 2 ? new Color(0.88f, 0.80f, 1f) : (tier == 1 ? new Color(1f, 0.82f, 0.82f) : Color.white)));
                Color ringColor = tier >= 2 ? SuperPurple : (tier == 1 ? HardRed : line);
                Image ring = UiKit.MakeImage(_levelsGrid, "Ring" + id, UiPremium.Round, unlocked ? ringColor : new Color(0.48f, 0.52f, 0.60f));
                UiKit.Place(ring.rectTransform, 0.5f, 0f, at.x, at.y - (size + 22f) * 0.5f, size + 22f, size + 22f);
                var ringShadow = ring.gameObject.AddComponent<Shadow>();
                ringShadow.effectColor = new Color(0f, 0.02f, 0.10f, 0.45f);
                ringShadow.effectDistance = new Vector2(0f, -8f);
                Button b = UiPremium.MakeRoundButton(ring.transform, UiPremium.Round, fill, () =>
                {
                    _app.Audio.Play(Sfx.Click);
                    StartLevelChecked(levelId);
                }, size);
                UiKit.Place((RectTransform)b.transform, 0.5f, 0.5f, 0f, 0f, size, size);
                b.interactable = unlocked;
                if (tier > 0)
                {
                    Image mark = UiKit.MakeImage(ring.transform, "Hard", UiPremium.Round, tier >= 2 ? SuperPurple : HardRed);
                    UiKit.Place(mark.rectTransform, 1f, 1f, 8f, 8f, 56f, 56f);
                    Text bang = UiPremium.Heading(mark.transform, tier >= 2 ? "!!" : "!", 34, Color.white, new Color(0.30f, 0.02f, 0.06f, 0.9f));
                    UiKit.Stretch(bang.rectTransform, 0f, 4f, 0f, 0f);
                }
                if (!unlocked)
                {
                    UiKit.AddIcon(b.transform, "lock", size * 0.55f, 0.5f, 0.5f, 0f, 4f);
                    continue;
                }
                Text number = UiPremium.Heading(b.transform, id.ToString(), isHere ? 56 : 46, isHere ? Color.white : UiPremium.DeepBlue,
                    isHere ? new Color(0.55f, 0.28f, 0.02f, 0.95f) : new Color(1f, 1f, 1f, 0.6f));
                UiKit.Stretch(number.rectTransform, 4f, 8f, 4f, 0f);
                number.resizeTextForBestFit = true;
                number.resizeTextMinSize = 24;
                number.resizeTextMaxSize = isHere ? 56 : 46;
                for (int k = 0; k < 3; k++)
                    UiKit.AddIcon(ring.transform, k < stars ? "star" : "star_off", 46f, 0.5f, 0f, (k - 1) * 42f, -14f + (k == 1 ? -6f : 0f));
                if (isHere)
                {
                    here = ring.rectTransform;
                    // The conductor waits at the player's station, waving.
                    Sprite wave = UiKit.Art("conductor_wave");
                    if (wave != null)
                    {
                        Image guide = UiKit.MakeImage(ring.transform, "Conductor", wave, Color.white);
                        guide.preserveAspect = true;
                        UiKit.Place(guide.rectTransform, 0.5f, 1f, at.x > 0f ? -170f : 170f, 40f, 220f, 220f);
                        guide.gameObject.AddComponent<Bob>().Height = 6f;
                    }
                }
            }

            string lineName = Loc.T(Chapters.Names[Mathf.Min(_levelsPage, Chapters.Names.Length - 1)]);
            _levelsBannerName.text = lineName;
            _levelsPageLabel.text = first + " - " + last;
            UiKit.LabelOf(_levelsPlay).text = Loc.F("Level {0}", current);
            _levelsPrev.interactable = _levelsPage > 0;
            _levelsNext.interactable = _levelsPage < pages - 1;

            // Scroll so the player's station (or the bottom of the line) sits low in the view.
            Canvas.ForceUpdateCanvases();
            float viewH = ((RectTransform)_levelsScroll.viewport).rect.height;
            float contentH = _levelsGrid.sizeDelta.y;
            float target = here != null ? here.anchoredPosition.y - viewH * 0.35f : 0f;
            float maxScroll = Mathf.Max(0f, contentH - viewH);
            _levelsScroll.StopMovement();
            _levelsScroll.verticalNormalizedPosition = maxScroll > 0f ? Mathf.Clamp01(target / maxScroll) : 0f;
        }

        /// <summary>Stretches the map's viewport from the safe area out to the screen's own edges.</summary>
        private void FitLevelsToScreen()
        {
            var screen = _root.parent as RectTransform;
            var viewport = (RectTransform)_levelsScroll.viewport;
            if (screen == null) return;
            var c = new Vector3[4];
            var r = new Vector3[4];
            screen.GetWorldCorners(c);
            _root.GetWorldCorners(r);
            float unit = Mathf.Max(0.0001f, _root.lossyScale.y);
            viewport.offsetMin = new Vector2(0f, -(r[0].y - c[0].y) / unit);
            viewport.offsetMax = new Vector2(0f, (c[1].y - r[1].y) / unit);
        }

        // ------------------------------------------------------------------ level intro

        private GameObject _intro;

        /// <summary>
        /// A level opens with a ribbon "Level N" dropping in over the station and the goal under it; the goal then
        /// flies up into the boarding bar. Taps go straight through to the game, so playing at once just plays.
        /// </summary>
        private void ShowLevelIntro(int levelId, BoardState state)
        {
            if (_intro != null) Destroy(_intro);
            _intro = null;
            if (GameSettings.ReducedMotion || !isActiveAndEnabled || _hudTrack == null) return;
            StartCoroutine(IntroRoutine(levelId, state));
        }

        private IEnumerator IntroRoutine(int levelId, BoardState state)
        {
            yield return null;   // the tutorial decides on the level's first frame whether it guides this level
            if (_app.Tutorial.IsGuiding || _app.States.Current != AppState.Playing) yield break;
            // Hard and Super Hard levels announce themselves with a drum hit instead of the usual whoosh.
            _app.Audio.Play(_app.Services.Levels.Get(levelId).Tier > 0 ? Sfx.HardLevel : Sfx.LevelIntro);
            RectTransform root = UiKit.Stretch(UiKit.MakeRect("LevelIntro", _root));
            _intro = root.gameObject;
            _flying.Add(_intro);

            Sprite ribbonArt = UiKit.Art("ribbon");
            const float BandWidth = 900f, BandY = -250f, GoalY = -410f;
            float bandHeight = ribbonArt != null ? BandWidth * ribbonArt.rect.height / ribbonArt.rect.width : 150f;
            Image band = UiKit.MakeImage(root, "Ribbon", ribbonArt != null ? ribbonArt : UiPremium.Tag, ribbonArt != null ? Color.white : UiPremium.Red);
            band.preserveAspect = ribbonArt != null;
            RectTransform bandRt = UiKit.Place(band.rectTransform, 0.5f, 0.5f, 0f, BandY, BandWidth, bandHeight);
            Text title = UiPremium.Heading(band.transform, Loc.F("Level {0}", levelId), 72, Color.white, new Color(0.50f, 0.06f, 0.10f, 0.95f));
            UiKit.Place(title.rectTransform, 0.5f, 0.5f, 0f, ribbonArt != null ? bandHeight * 0.13f : 0f, BandWidth * 0.62f, 110f);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 30;
            title.resizeTextMaxSize = 72;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            int tier = _app.Game.Level != null ? _app.Game.Level.Tier : 0;
            if (tier > 0)
                UiPremium.Flag(band.transform, tier >= 2 ? "Super Hard Level" : "Hard Level", tier >= 2 ? SuperPurple : HardRed, 0.5f, 1f, 0f, 6f, 420f);

            // The goal: a passenger token and how many have to board (and the move limit, if any).
            RectTransform goal = UiKit.Place(UiKit.MakeRect("Goal", root), 0.5f, 0.5f, 0f, GoalY, 580f, 116f);
            Image rim = UiKit.MakeImage(goal, "Rim", UiPremium.Pill, new Color(1f, 0.74f, 0.20f));
            UiKit.Stretch(rim.rectTransform);
            var rimShadow = rim.gameObject.AddComponent<Shadow>();
            rimShadow.effectColor = new Color(0f, 0.02f, 0.10f, 0.4f);
            rimShadow.effectDistance = new Vector2(0f, -6f);
            Image plate = UiKit.MakeImage(goal, "Board", UiPremium.Pill, new Color(0.10f, 0.17f, 0.38f, 0.97f));
            UiKit.Stretch(plate.rectTransform, 6f, 6f, 6f, 6f);
            Image token = UiKit.MakeImage(goal, "Token", UiPremium.Round, UiPremium.Green);
            UiKit.Place(token.rectTransform, 0f, 0.5f, 18f, 0f, 86f, 86f);
            Image person = UiKit.MakeImage(token.transform, "Person", UiPremium.Rider, Color.white);
            UiKit.Stretch(person.rectTransform, 14f, 12f, 14f, 16f);
            string goalText = Loc.F("{0} passengers", state.Total);
            if (state.MoveLimit > 0) goalText += "  ·  " + Loc.F("{0} moves", state.MoveLimit);
            Text goalLabel = UiPremium.Heading(goal, goalText, 46, Color.white, new Color(0.03f, 0.06f, 0.20f, 0.95f));
            UiKit.Stretch(goalLabel.rectTransform, 116f, 8f, 30f, 6f);
            goalLabel.resizeTextForBestFit = true;
            goalLabel.resizeTextMinSize = 24;
            goalLabel.resizeTextMaxSize = 46;
            foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            var bandGroup = band.gameObject.AddComponent<CanvasGroup>();
            var goalGroup = goal.gameObject.AddComponent<CanvasGroup>();
            goal.localScale = Vector3.zero;

            // In: the ribbon drops and bounces, the goal pops under it.
            _app.Audio.Play(Sfx.MascotPop);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
            {
                if (root == null) yield break;
                bandRt.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(BandY + 520f, BandY, Ease.OutBack(Mathf.Min(1f, t / 0.7f))));
                goal.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01((t - 0.35f) / 0.65f));
                yield return null;
            }
            for (float t = 0f; t < 1.0f; t += Time.unscaledDeltaTime)
            {
                if (root == null) yield break;
                yield return null;
            }

            // Out: the ribbon floats up and fades, the goal flies into the boarding bar.
            Vector2 goalStart = goal.anchoredPosition;
            _app.Audio.Play(Sfx.Select);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
            {
                if (root == null || _hudTrack == null) yield break;
                Vector2 end = root.InverseTransformPoint(_hudTrack.TransformPoint(_hudTrack.rect.center));
                float e = Ease.Smooth(t);
                goal.anchoredPosition = Vector2.Lerp(goalStart, end, e * e);
                goal.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, e);
                goalGroup.alpha = 1f - Mathf.Clamp01((t - 0.8f) / 0.2f);
                bandRt.anchoredPosition = new Vector2(0f, BandY + 140f * e);
                bandGroup.alpha = 1f - Mathf.Clamp01(t / 0.6f);
                yield return null;
            }
            if (root != null) Destroy(root.gameObject);
            _intro = null;
            _app.Audio.Play(Sfx.CoinTick);
            yield return BumpTrack();
        }

        // ------------------------------------------------------------------ boarded counter

        private void ShowProgress()
        {
            BoardState state = _progressState;
            if (state == null || _hudProgress == null) return;
            int shown = Mathf.Clamp(_boardedShown, 0, state.Total);
            _hudFillTarget = Mathf.Lerp(40f, 472f, state.Total > 0 ? (float)shown / state.Total : 0f);
            string progress = Loc.F("Boarded {0} / {1}", shown, state.Total);
            if (state.StageCount > 1) progress += Loc.F("   Wave {0}/{1}", state.Stage + 1, state.StageCount);
            if (state.MoveLimit > 0) progress += Loc.F("   Moves left {0}", state.MovesRemaining);
            _hudProgress.text = progress;
        }

        private void AddBoarded(int count)
        {
            _boardedShown = Mathf.Min(_boardedShown + count, _boardedTarget);
            ShowProgress();
        }

        /// <summary>
        /// The riders of a departing train fly from it to the boarding bar as little line-coloured tokens; each one
        /// that lands adds one to the count and bumps the bar.
        /// </summary>
        public void CollectBoarded(Vector3 world, int count, int line)
        {
            if (count <= 0) return;
            if (!isActiveAndEnabled || _hudTrack == null || !_hudTrack.gameObject.activeInHierarchy || GameSettings.ReducedMotion
                || _app.Station == null || _app.Station.Cam == null)
            {
                AddBoarded(count);
                return;
            }
            StartCoroutine(CollectRoutine(world, count, line));
        }

        private IEnumerator CollectRoutine(Vector3 world, int count, int line)
        {
            _collecting++;
            Vector2 start;
            Vector3 screen = _app.Station.Cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, UiCamera, out start);
            Color color = Palette.Line(line);
            var tokens = new RectTransform[count];
            for (int i = 0; i < count; i++)
            {
                Image disc = UiKit.MakeImage(_root, "Rider", UiPremium.Round, color);
                tokens[i] = UiKit.Place(disc.rectTransform, 0.5f, 0.5f, start.x, start.y, 74f, 74f);
                tokens[i].pivot = new Vector2(0.5f, 0.5f);
                Image person = UiKit.MakeImage(disc.transform, "Person", UiPremium.Rider, Color.white);
                UiKit.Stretch(person.rectTransform, 12f, 10f, 12f, 14f);
                var shadow = disc.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0.02f, 0.10f, 0.35f);
                shadow.effectDistance = new Vector2(0f, -4f);
                tokens[i].localScale = Vector3.zero;
                _flying.Add(disc.gameObject);
            }
            const float Stagger = 0.09f, Flight = 0.62f;
            float total = Stagger * (count - 1) + Flight;
            int landed = 0;
            for (float t = 0f; landed < count; t += Time.unscaledDeltaTime)
            {
                // The bar's leading edge moves as tokens land, so aim at where it is now.
                Vector3 edge = _hudFill.TransformPoint(new Vector3(_hudFill.rect.xMax, 0f, 0f));
                Vector2 end = _root.InverseTransformPoint(edge);
                for (int i = 0; i < count; i++)
                {
                    RectTransform rt = tokens[i];
                    if (rt == null) continue;
                    float k = (t - i * Stagger) / Flight;
                    if (k <= 0f) continue;
                    if (k >= 1f)
                    {
                        Destroy(rt.gameObject);
                        tokens[i] = null;
                        landed++;
                        AddBoarded(1);
                        _app.Audio.Play(Sfx.CoinTick);
                        StartCoroutine(BumpTrack());
                        continue;
                    }
                    // Out of the train with a little sideways spread, then a curve up to the bar.
                    float spread = (i - (count - 1) * 0.5f) * 70f;
                    Vector2 control = new Vector2(Mathf.Lerp(start.x, end.x, 0.25f) + spread, Mathf.Max(start.y, end.y) - 60f + 220f);
                    float e = Ease.Smooth(k);
                    Vector2 a = Vector2.Lerp(start, control, e), b = Vector2.Lerp(control, end, e);
                    rt.anchoredPosition = Vector2.Lerp(a, b, e);
                    float pop = Mathf.Min(1f, k / 0.18f);
                    rt.localScale = Vector3.one * (Ease.OutBack(pop) * Mathf.Lerp(1.1f, 0.55f, k * k));
                }
                if (t > total + 1f) break;   // never hang on a lost token
                yield return null;
            }
            for (int i = 0; i < count; i++)
                if (tokens[i] != null) { Destroy(tokens[i].gameObject); AddBoarded(1); }
            _collecting--;
        }

        private IEnumerator BumpTrack()
        {
            if (_hudTrack == null) yield break;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
            {
                if (_hudTrack == null) yield break;
                _hudTrack.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            if (_hudTrack != null) _hudTrack.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ praise

        /// <summary>A big gold word that pops up over a spot in the station, then rises and fades.</summary>
        public void Praise(string word, Vector3 world, int level)
        {
            if (!isActiveAndEnabled || _app.Station == null || _app.Station.Cam == null) return;
            StartCoroutine(PraiseRoutine(word, world, level));
        }

        private IEnumerator PraiseRoutine(string word, Vector3 world, int level)
        {
            Vector3 screen = _app.Station.Cam.WorldToScreenPoint(world);
            if (screen.z < 0f) yield break;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, UiCamera, out local);
            local.x = Mathf.Clamp(local.x, -300f, 300f) * 0.5f;
            local.y = -60f;
            RectTransform holder = UiKit.Place(UiKit.MakeRect("Praise", _root), 0.5f, 0.5f, local.x, local.y, 600f, 160f);
            _flying.Add(holder.gameObject);
            Color[] fills = { new Color(1f, 0.92f, 0.45f), new Color(1f, 0.80f, 0.25f), new Color(1f, 0.62f, 0.30f), new Color(1f, 0.45f, 0.62f) };
            Text text = UiPremium.Heading(holder, word, 74 + level * 8, fills[Mathf.Clamp(level, 0, fills.Length - 1)], new Color(0.40f, 0.12f, 0.02f, 1f));
            UiKit.Stretch(text.rectTransform);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
            if (level >= 1) _app.Audio.Play(Sfx.Star);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.1f)
            {
                if (holder == null) yield break;
                float pop = GameSettings.ReducedMotion ? 1f : Ease.OutBack(Mathf.Min(1f, t / 0.22f));
                holder.localScale = Vector3.one * pop;
                holder.localRotation = Quaternion.Euler(0f, 0f, (level % 2 == 0 ? -1f : 1f) * 6f * (1f - Mathf.Min(1f, t / 0.3f)));
                holder.anchoredPosition = local + new Vector2(0f, 50f * Ease.OutCubic(t));
                Color c = text.color;
                c.a = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                text.color = c;
                outline.effectColor = new Color(1f, 1f, 1f, 0.9f * c.a);
                yield return null;
            }
            if (holder != null) Destroy(holder.gameObject);
        }

        // ------------------------------------------------------------------ lives

        private long Now() { return LivesManager.Now(DateTime.UtcNow); }

        private static string Clock(long seconds)
        {
            return seconds >= 3600 ? string.Format("{0}:{1:00}:{2:00}", seconds / 3600, seconds / 60 % 60, seconds % 60)
                : string.Format("{0:00}:{1:00}", seconds / 60, seconds % 60);
        }

        /// <summary>The lives counter on the menu: a turning heart with the count on it and the refill clock beside it.</summary>
        private void BuildLivesPill(RectTransform menu)
        {
            RectTransform holder = UiKit.Place(UiKit.MakeRect("Lives", menu), 0f, 1f, 164f, -40f, 290f, 100f);
            Image pill = UiKit.MakeImage(holder, "Pill", UiPremium.Pill, new Color(0.10f, 0.20f, 0.45f, 0.92f));
            UiKit.Place(pill.rectTransform, 0.5f, 0.5f, 14f, 0f, 250f, 76f);
            FlipBook heart = UiKit.MakeFlipBook(holder, "heart_spin", 132f);
            if (heart != null)
            {
                ((RectTransform)heart.transform).anchorMin = ((RectTransform)heart.transform).anchorMax = new Vector2(0f, 0.5f);
                ((RectTransform)heart.transform).anchoredPosition = new Vector2(46f, 2f);
                heart.Interval = 4f;
            }
            else UiKit.AddIcon(holder, "heart", 120f, 0f, 0.5f, 46f, 2f);
            // The count sits in the middle of the heart.
            _menuInfinity = UiKit.AddIcon(holder, "infinity", 70f, 0f, 0.5f, 46f, 6f);
            _menuInfinity.gameObject.SetActive(false);
            _menuLives = UiPremium.Heading(holder, "5", 46, Color.white, new Color(0.40f, 0.0f, 0.04f, 0.95f));
            UiKit.Place(_menuLives.rectTransform, 0f, 0.5f, 46f, 8f, 90f, 80f);
            _menuLives.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _menuLivesTimer = UiKit.MakeText(holder, "", 36, Color.white);
            UiKit.Stretch(_menuLivesTimer.rectTransform, 110f, 8f, 16f, 4f);
            _menuLivesTimer.resizeTextForBestFit = true;
            _menuLivesTimer.resizeTextMinSize = 20;
            _menuLivesTimer.resizeTextMaxSize = 36;
            UiKit.Emboss(_menuLivesTimer, new Color(0.03f, 0.08f, 0.22f, 0.95f));
            // Tapping the counter shows the lives popup (refill, ad, countdown).
            var tap = pill.gameObject.AddComponent<Button>();
            pill.raycastTarget = true;
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => { _app.Audio.Play(Sfx.Click); OpenNoLives(); });
        }

        private void RefreshLives()
        {
            if (_menuLives == null) return;
            LivesManager lives = _app.Services.Lives;
            long now = Now();
            int count = lives.Count(now);
            bool unlimited = lives.IsUnlimited(now);
            string clock = unlimited ? Clock(lives.UnlimitedSecondsLeft(now)) : count >= lives.Max ? Loc.T("Full") : Clock(lives.SecondsToNext(now));
            _menuLives.text = count.ToString();
            _menuLives.gameObject.SetActive(!unlimited);
            if (_menuInfinity != null) _menuInfinity.gameObject.SetActive(unlimited);
            _menuLivesTimer.text = clock;
            if (_noLives != null && _noLives.activeSelf)
            {
                bool full = count >= lives.Max;
                _noLivesCount.gameObject.SetActive(!unlimited);
                _noLivesInfinity.gameObject.SetActive(unlimited);
                _noLivesTimer.text = unlimited ? Loc.F("Unlimited lives: {0}", clock)
                    : full ? Loc.T("All lives are full!") : Loc.F("Next life in {0}", clock);
                bool offers = !full && !unlimited;
                _refillButton.gameObject.SetActive(offers);
                _livesUnlimitedButton.gameObject.SetActive(offers);
                _livesAdButton.gameObject.SetActive(offers);
                _livesPlayButton.gameObject.SetActive(!offers);
                // The card ends under the last button: three offers, or the one Play button.
                var livesPanel = (RectTransform)_noLives.transform.Find("Panel");
                if (livesPanel != null) livesPanel.sizeDelta = new Vector2(900f, offers ? 1180f : 1000f);
                foreach (Image pip in _lifePips) pip.gameObject.SetActive(!unlimited);
                ShowLifeCount(count);
            }
        }

        /// <summary>Starts a level when there is a life to play it with; otherwise offers ways to get one.</summary>
        private void StartLevelChecked(int levelId)
        {
            if (_app.Services.Lives.CanPlay(Now())) _app.Game.StartLevel(levelId);
            else OpenNoLives();
        }

        private void RestartChecked()
        {
            if (_app.Services.Lives.CanPlay(Now())) _app.Game.Restart();
            else
            {
                _app.GoToMenu();
                OpenNoLives();
            }
        }

        /// <summary>Leaving a level part-way costs a life once the player has made a move, as giving up would.</summary>
        private void LeaveLevel(Action next)
        {
            GameController game = _app.Game;
            bool started = game.Board != null && (game.Board.CanUndo || game.Board.State.Boarded > 0);
            if (started) SpendLife(next);
            else next();
        }

        /// <summary>Takes a life with the breaking-heart animation, then carries on.</summary>
        private void SpendLife(Action next)
        {
            int level = _app.Game != null && _app.Game.Level != null ? _app.Game.Level.Id : 0;
            if (_app.Services.Lives.Lose(Now(), level)) StartCoroutine(HeartBreak());
            next();
            Refresh();
        }

        private IEnumerator HeartBreak()
        {
            _app.Audio.Play(Sfx.HeartBreak);
            RectTransform holder = UiKit.Place(UiKit.MakeRect("HeartBreak", _root), 0.5f, 0.5f, 0f, 120f, 420f, 420f);
            _flying.Add(holder.gameObject);
            Sprite whole = UiKit.Art("heart_0"), broken = UiKit.Art("heart_1");
            if (whole != null && broken != null) StartCoroutine(CrackHeart(holder, whole, broken));
            else
            {
                FlipBook flip = UiKit.MakeFlipBook(holder, "heart_break", 420f);
                if (flip != null) flip.PlayOnce(1.1f);
            }
            Text minus = UiPremium.Heading(holder, "-1", 96, Color.white, new Color(0.45f, 0.0f, 0.05f, 0.95f));
            UiKit.Place(minus.rectTransform, 0.5f, 0.5f, 0f, -230f, 300f, 120f);
            for (float t = 0f; t < 1.4f; t += Time.unscaledDeltaTime)
            {
                if (holder == null) yield break;
                minus.rectTransform.anchoredPosition = new Vector2(0f, -230f + t * 60f);
                minus.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1.6f - t * 1.2f));
                yield return null;
            }
            if (holder != null) Destroy(holder.gameObject);
        }

        /// <summary>The painted heart pops in, trembles, cracks in two (Art/heart_0, heart_1) and sinks away.</summary>
        private static IEnumerator CrackHeart(RectTransform holder, Sprite whole, Sprite broken)
        {
            Image heart = UiKit.MakeImage(holder, "Heart", whole, Color.white);
            heart.preserveAspect = true;
            RectTransform rt = UiKit.Place(heart.rectTransform, 0.5f, 0.5f, 0f, 0f, 360f, 360f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
            {
                if (rt == null) yield break;
                rt.localScale = Vector3.one * Ease.OutBack(t);
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
            {
                if (rt == null) yield break;
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 10f) * 8f * t);
                yield return null;
            }
            if (rt == null) yield break;
            rt.localRotation = Quaternion.identity;
            heart.sprite = broken;
            Haptics.Tap();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f)
            {
                if (rt == null) yield break;
                rt.localScale = Vector3.one * (1f + 0.12f * Ease.OutCubic(Mathf.Min(1f, t * 4f)));
                rt.anchoredPosition = new Vector2(0f, -120f * t * t);
                heart.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((t - 0.4f) / 0.6f));
                yield return null;
            }
        }

        /// <summary>A small "-1 heart" badge on buttons that cost a life.</summary>
        private static void LifeCostTag(Transform button)
        {
            RectTransform tag = UiKit.Place(UiKit.MakeRect("LifeCost", button), 1f, 0.5f, -70f, 4f, 120f, 80f);
            Image heart = UiKit.AddIcon(tag, "heart", 70f, 0.5f, 0.5f, 18f, 0f);
            Text t = UiPremium.Heading(heart.transform, "-1", 30, Color.white, new Color(0.40f, 0.0f, 0.04f, 0.95f));
            UiKit.Stretch(t.rectTransform, 0f, 6f, 0f, 0f);
        }

        /// <summary>Lives popup: the count on a big turning heart, the refill clock, a coin refill and a rewarded ad.</summary>
        private void BuildNoLives()
        {
            RectTransform body;
            _noLives = UiPremium.Modal(_root, "Lives", "Lives", 900f, 1180f, () => { _app.Audio.Play(Sfx.Click); _noLives.SetActive(false); }, out body);
            UiPremium.Rays(body, 620f, 0f, 0f, 0.75f);
            RectTransform rays = (RectTransform)body.Find("Rays");
            if (rays != null) { rays.anchorMin = rays.anchorMax = new Vector2(0.5f, 1f); rays.anchoredPosition = new Vector2(0f, -195f); }
            // The big glossy heart with the count on it.
            FlipBook heart = UiKit.MakeFlipBook(body, "heart_spin", 320f);
            RectTransform heartRect = heart != null ? (RectTransform)heart.transform : UiKit.AddIcon(body, "heart", 320f).rectTransform;
            heartRect.anchorMin = heartRect.anchorMax = new Vector2(0.5f, 1f);
            heartRect.anchoredPosition = new Vector2(0f, -195f);
            if (heart != null) heart.Interval = 2.5f;
            heartRect.gameObject.AddComponent<Beat>();
            _noLivesCount = UiPremium.Heading(heartRect, "0", 120, Color.white, new Color(0.36f, 0.0f, 0.05f, 0.95f));
            UiKit.Stretch(_noLivesCount.rectTransform, 0f, 30f, 0f, 0f);
            _noLivesInfinity = UiKit.AddIcon(heartRect, "infinity", 170f, 0.5f, 0.5f, 0f, 12f);
            _noLivesInfinity.gameObject.SetActive(false);

            // One small heart per life: full ones glossy, spent ones as hollow outlines.
            int max = _app.Services.Lives.Max;
            _lifePips = new Image[max];
            const float Pip = 74f, PipGap = 14f;
            for (int i = 0; i < max; i++)
            {
                float x = (i - (max - 1) * 0.5f) * (Pip + PipGap);
                _lifePips[i] = UiKit.AddIcon(body, "heart", Pip, 0.5f, 1f, x, -405f);
            }

            // Status: "All lives are full!", the countdown to the next life, or unlimited time left, on a dark pill.
            Image status = UiKit.MakeImage(body, "Status", UiPremium.Pill, new Color(0.07f, 0.16f, 0.40f, 0.92f));
            UiKit.Place(status.rectTransform, 0.5f, 1f, 0f, -495f, 660f, 80f);
            _noLivesTimer = UiPremium.Heading(status.transform, "", 42, Color.white, UiPremium.DeepBlue);
            UiKit.Stretch(_noLivesTimer.rectTransform, 20f, 4f, 20f, 4f);
            _noLivesTimer.resizeTextForBestFit = true;
            _noLivesTimer.resizeTextMinSize = 24;
            _noLivesTimer.resizeTextMaxSize = 42;

            // Three plain offers, each one painted button: an icon, a fine divider, the words, and the price on a chip.
            GameServices s = _app.Services;
            _refillButton = OfferButton(body, "Refill lives", "btn_green", Palette.UiGreen, "heart", s.Lives.RefillCost, () =>
            {
                if (s.Lives.RefillWithCoins(Now())) { _app.Audio.Play(Sfx.Coins); Toast("Lives refilled!"); }
                else { _app.Audio.Play(Sfx.Invalid); Toast("Not enough coins"); }
                Refresh();
            }, 120f);
            UiKit.Place((RectTransform)_refillButton.transform, 0.5f, 1f, 0f, -600f, LivesOfferWidth, 120f);
            _livesUnlimitedButton = OfferButton(body, "1 hour unlimited", "btn_blue", Palette.UiPrimary, "infinity", s.Lives.UnlimitedCost, () =>
            {
                if (s.Lives.BuyUnlimited(Now())) { _app.Audio.Play(Sfx.Achievement); Toast("Unlimited lives started!"); }
                else { _app.Audio.Play(Sfx.Invalid); Toast("Not enough coins"); }
                Refresh();
            }, 110f);
            UiKit.Place((RectTransform)_livesUnlimitedButton.transform, 0.5f, 1f, 0f, -738f, LivesOfferWidth, 110f);
            _livesAdButton = OfferButton(body, "Watch: +1 life", "btn_orange", UiPremium.Orange, null, -1, () =>
            {
                s.AdsCoordinator.RequestRewarded(() => s.Lives.Add(1, Now()), ok =>
                {
                    if (ok) { _app.Audio.Play(Sfx.Coins); Toast("+1 life"); }
                    else Toast("No ad available right now");
                    Refresh();
                });
            }, 110f);
            UiKit.Place((RectTransform)_livesAdButton.transform, 0.5f, 1f, 0f, -866f, LivesOfferWidth, 110f);
            // With every life there (or unlimited lives running), the popup just invites the player back in.
            _livesPlayButton = Btn(body, "PLAY", UiPremium.Green, () =>
            {
                _noLives.SetActive(false);
                StartLevelChecked(_app.CurrentLevelId);
            }, LivesOfferWidth, 136f, 60);
            UiKit.Place((RectTransform)_livesPlayButton.transform, 0.5f, 1f, 0f, -660f, LivesOfferWidth, 136f);
            ArtButton(_livesPlayButton, "btn_green");
        }

        private const float LivesOfferWidth = 700f;

        /// <summary>
        /// An offer as one painted button: on the left an icon (or the red play badge of a video), a fine divider,
        /// the words, and on the right the coin price on a cream chip (none for a video).
        /// </summary>
        private Button OfferButton(Transform parent, string label, string art, Color color, string icon, int price, Action onClick, float h)
        {
            const float w = LivesOfferWidth;
            Button b = Btn(parent, label, color, onClick, w, h, (int)(h * 0.38f));
            if (!ArtButton(b, art)) GoldRim(b);
            if (icon != null) UiKit.AddIcon(b.transform, icon, h * 0.68f, 0f, 0.5f, 74f, 4f);
            else
            {
                Image video = UiKit.MakeImage(b.transform, "Video", UiKit.Rounded, new Color(0.88f, 0.16f, 0.22f));
                UiKit.Place(video.rectTransform, 0f, 0.5f, 34f, 4f, 84f, 64f);
                UiKit.AddIcon(video.transform, "play", 38f, 0.5f, 0.5f, 3f, 0f);
            }
            Divider(b.transform, 140f, h * 0.56f);
            float right = price >= 0 ? 230f : 30f;
            UiKit.Stretch(UiKit.LabelOf(b).rectTransform, 150f, 10f, right, 6f);
            if (price < 0) return b;
            Divider(b.transform, w - 222f, h * 0.56f);
            RectTransform chip = UiKit.Place(UiKit.MakeRect("Price", b.transform), 1f, 0.5f, -30f, 4f, 176f, h * 0.58f);
            Image face = UiKit.MakeImage(chip, "Chip", UiPremium.Pill, new Color(1f, 0.98f, 0.92f, 0.98f));
            UiKit.Stretch(face.rectTransform);
            UiKit.AddIcon(chip, "coin", h * 0.46f, 0f, 0.5f, 30f, 0f);
            Text amount = UiPremium.Heading(chip, Loc.Number(price), 38, new Color(0.10f, 0.36f, 0.10f), new Color(1f, 1f, 1f, 0f));
            UiKit.Stretch(amount.rectTransform, 58f, 2f, 10f, 2f);
            return b;
        }

        /// <summary>
        /// Shows the lives count on the popup. When it goes up (refill, ad, a life coming back) the new hearts pop
        /// in one after another with a sparkle and the number counts up with them.
        /// </summary>
        private void ShowLifeCount(int count)
        {
            if (_lifePips == null) return;
            if (_livesShown < 0 || count <= _livesShown || !_noLives.activeInHierarchy)
            {
                if (_livesFill != null) { StopCoroutine(_livesFill); _livesFill = null; }
                _livesShown = count;
                _noLivesCount.text = count.ToString();
                for (int i = 0; i < _lifePips.Length; i++) SetPip(i, i < count);
                return;
            }
            if (_livesFill != null) return;
            _livesFill = StartCoroutine(FillLives(_livesShown, count));
        }

        private void SetPip(int i, bool full)
        {
            _lifePips[i].sprite = UiKit.Icon(full ? "heart" : "heart_empty");
            _lifePips[i].color = Color.white;
            _lifePips[i].rectTransform.localScale = Vector3.one;
        }

        private IEnumerator FillLives(int from, int to)
        {
            for (int i = from; i < to && i < _lifePips.Length; i++)
            {
                SetPip(i, true);
                _livesShown = i + 1;
                _noLivesCount.text = _livesShown.ToString();
                _app.Audio.Play(Sfx.Star);
                Haptics.Tap();
                RectTransform pip = _lifePips[i].rectTransform;
                RectTransform big = (RectTransform)_noLivesCount.transform.parent;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.28f)
                {
                    pip.localScale = Vector3.one * (GameSettings.ReducedMotion ? 1f : Ease.OutBack(t) * (1f + 0.25f * Mathf.Sin(t * Mathf.PI)));
                    big.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * Mathf.PI));
                    yield return null;
                }
                pip.localScale = Vector3.one;
                big.localScale = Vector3.one;
            }
            _livesFill = null;
        }

        private void OpenNoLives()
        {
            if (!_app.Services.Lives.CanPlay(Now()))
                _app.Services.Analytics.Track(AnalyticsEvents.LivesEmpty, new Dictionary<string, object> { { "level", _app.CurrentLevelId } });
            _livesShown = -1;
            _noLives.SetActive(true);
            _dailyTick = 0f;
            RefreshLives();
        }

        private float _dailyTick;

        /// <summary>
        /// The daily gift stays on the menu: bright and gently bobbing while there is a gift to collect, dimmed
        /// with a countdown to the next one once it has been collected.
        /// </summary>
        private void RefreshDaily()
        {
            if (_dailyButton == null) return;
            DateTime now = DateTime.UtcNow;
            bool ready = _app.Services.Economy.CanClaimDaily(EconomyManager.TodayNumber(now));
            _dailyButton.interactable = ready;
            Text label = UiKit.LabelOf(_dailyButton);
            if (_dailyBadge != null) _dailyBadge.gameObject.SetActive(ready);
            if (ready) label.text = Loc.T("Daily Gift");
            else
            {
                // On the bar the slot only has room for the clock.
                TimeSpan left = now.Date.AddDays(1) - now;
                label.text = string.Format("{0:00}:{1:00}:{2:00}", (int)left.TotalHours, left.Minutes, left.Seconds);
            }
            var bob = _dailyButton.GetComponent<Bob>();
            if (bob == null) bob = _dailyButton.gameObject.AddComponent<Bob>();
            bob.Height = 4f;
            bob.enabled = ready;
        }

        private void Update()
        {
            // Safety net: if the riders never arrive (the train waited, the level was left), show the true count.
            if (_boardedShown >= 0 && _boardedShown < _boardedTarget && _collecting == 0 && Time.unscaledTime - _boardedChanged > 6f)
            {
                _boardedShown = _boardedTarget;
                ShowProgress();
            }
            if (_hudFill != null && Mathf.Abs(_hudFill.sizeDelta.x - _hudFillTarget) > 0.5f)
                _hudFill.sizeDelta = new Vector2(Mathf.Lerp(_hudFill.sizeDelta.x, _hudFillTarget, Time.unscaledDeltaTime * 8f), _hudFill.sizeDelta.y);
            // The countdown on the daily gift ticks once a second while the menu is showing.
            bool counting = (_menu != null && _menu.activeInHierarchy) || (_noLives != null && _noLives.activeInHierarchy)
                || (_shop != null && _shop.activeInHierarchy) || (_starterPopup != null && _starterPopup.activeInHierarchy);
            if (!counting || Time.unscaledTime < _dailyTick) return;
            _dailyTick = Time.unscaledTime + 1f;
            RefreshDaily();
            RefreshLives();
            RefreshStarter();
        }

        private void OnDaily()
        {
            int granted = _app.Services.Economy.ClaimDaily(EconomyManager.TodayNumber(DateTime.UtcNow));
            if (granted <= 0) return;
            _app.Services.Analytics.Track(AnalyticsEvents.DailyGiftClaimed, new Dictionary<string, object> { { "coins", granted } });
            RevealReward("gift", Loc.F("Daily gift: +{0} coins", Loc.Number(granted)), granted);
        }

        private void WatchAdForCoins()
        {
            _app.Services.AdsCoordinator.RequestRewardedCoins(ok =>
            {
                if (ok) RevealReward("gift", Loc.F("+{0} coins", Loc.Number(_app.Services.Config.RewardedAdCoins)), _app.Services.Config.RewardedAdCoins);
                else Toast("No ad available right now");
            });
        }

        private void OnContinue()
        {
            int finished = _app.Game.Level.Id;
            Action next = () =>
            {
                if (_app.Services.Levels.Has(finished + 1)) StartLevelChecked(finished + 1);
                else
                {
                    _app.GoToMenu();
                    Toast("You cleared every station. More are on the way!");
                }
            };
            // The first time the starter offer is due it shows here, in place of this break's ad; closing it goes on.
            if (OpenStarterOfferIfDue(next)) return;
            // Interstitials are only ever considered here, between levels, never during a puzzle.
            _app.Services.AdsCoordinator.OnLevelTransition(finished, next);
        }

        // ------------------------------------------------------------------ results

        private void ShowWin(LevelResult result)
        {
            foreach (GameObject stray in _flying) if (stray != null) Destroy(stray);
            _flying.Clear();
            StopAllCoroutines();
            // Stopped coroutines leave no one to finish the boarded count or the bar bump: settle them here.
            _collecting = 0;
            _boardedShown = _boardedTarget;
            ShowProgress();
            if (_hudTrack != null) _hudTrack.localScale = Vector3.one;

            _winReward = result.CoinsAwarded;
            _winTitle.text = Loc.T(result.Stars >= 3 ? "Amazing!" : result.Stars == 2 ? "Great!" : "Good!");
            UiKit.LabelOf(_winNext).text = _app.Services.Levels.Has(result.LevelId + 1)
                ? Loc.F("Level {0}", result.LevelId + 1) : Loc.T("Continue");
            _winAdButton.gameObject.SetActive(false);
            ShowWinPromo(result.LevelId);
            // The card's plain lower half stretches to take the promo row when there is one.
            _winCard.sizeDelta = new Vector2(LoseCardWidth, (_winPromo.gameObject.activeSelf ? WinPromoY + 56f : WinNextY + 75f) + 165f);
            // The counter and the home button sit where the level's top bar has them.
            if (_hudCoins != null)
            {
                RectTransform hudPill = (RectTransform)_hudCoins.transform.parent;
                _winBankHolder.position = hudPill.position;
                Vector3 home = _winHome.transform.position;
                _winHome.transform.position = new Vector3(home.x, hudPill.position.y, home.z);
            }
            // The level's coins (and a star chest about to open) are paid already: the counter holds them back
            // until they land.
            int pending = result.CoinsAwarded + result.ChestCoins;
            _coinDisplay = GameSettings.ReducedMotion ? -1 : Mathf.Max(0, _app.Services.Economy.Coins - pending);
            Refresh();
            ShowChest(result.ChestBefore);
            StartCoroutine(Celebrate(result));
        }

        /// <summary>Sets the amount on the reward chip, which fits it with the turning coin just left of it.</summary>
        private void SetWinCoins(int amount)
        {
            _winCoins.text = "+" + Loc.Number(amount);
            float textW = _winCoins.preferredWidth;
            // The plain pill fits the amount; the painted plaque keeps its size.
            if (_winChip.sprite == UiPremium.Pill) _winChip.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(textW + 190f, 280f, 720f), 90f);
            _winCoins.rectTransform.anchoredPosition = new Vector2(34f, 2f);
            if (_winCoinSpin != null) ((RectTransform)_winCoinSpin.transform).anchoredPosition = new Vector2(34f - textW * 0.5f - 64f, 2f);
        }

        private int ChestSize { get { return Mathf.Max(1, _app.Services.Config.StarChestStars); } }

        /// <summary>Width of the star chest bar's fill for a number of stars.</summary>
        private float ChestFillWidth(int stars)
        {
            return Mathf.Lerp(54f, ChestTrackWidth, Mathf.Clamp01((float)stars / ChestSize));
        }

        private void ShowChest(int stars)
        {
            int size = ChestSize;
            stars = Mathf.Clamp(stars, 0, size);
            _chestFill.gameObject.SetActive(stars > 0);
            _chestFill.sizeDelta = new Vector2(ChestFillWidth(stars), _chestFill.sizeDelta.y);
            _chestCount.text = stars >= size ? Loc.T("Ready to open!") : stars + "/" + size;
            _chestPrize.text = "+" + Loc.Number(_app.Services.Config.StarChestCoins);
            // One star from full, the chest starts rattling to say so.
            _chestIdle.Ready = size - stars <= 1;
            _chestIdle.enabled = true;
            _chestIcon.localRotation = Quaternion.identity;
            _chestIcon.localScale = Vector3.one;
            _chestStar.localScale = Vector3.one;
        }

        /// <summary>
        /// The level's new stars leave the big win stars one by one and fly to the tip of the star chest bar. A full
        /// bar shakes the chest, which then opens in the reward reveal and pays its coins.
        /// </summary>
        private IEnumerator FillChest(LevelResult result)
        {
            int size = ChestSize;
            int shown = result.ChestBefore;
            float unit = _root.lossyScale.x;
            for (int k = 0; k < result.NewStars; k++)
            {
                // Moved on already (Continue, Menu): the coins are paid, just show the true balance.
                if (_app.States.Current != AppState.LevelComplete) { _coinDisplay = -1; Refresh(); yield break; }
                int source = Mathf.Clamp(result.Stars - result.NewStars + k, 0, 2);
                Vector3 from = _winStars[source].rectTransform.position;
                Image star = Floating("star", from, 96f);
                RectTransform rt = star.rectTransform;
                Vector3 control = from + new Vector3(160f, 160f, 0f) * unit;
                float tipX = _chestTrack.rect.xMin + 6f + ChestFillWidth(Mathf.Min(shown + 1, size)) - 20f;
                _app.Audio.Play(Sfx.Select);
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
                {
                    if (rt == null) yield break;
                    Vector3 to = _chestTrack.TransformPoint(new Vector3(tipX, 0f, 0f));
                    float e = Ease.Smooth(t);
                    rt.position = Vector3.Lerp(Vector3.Lerp(from, control, e), Vector3.Lerp(control, to, e), e);
                    rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, e);
                    rt.localRotation = Quaternion.Euler(0f, 0f, -300f * e);
                    yield return null;
                }
                if (rt != null) Destroy(rt.gameObject);
                // The fill grows to its new length rather than jumping.
                float w0 = ChestFillWidth(shown);
                shown++;
                ShowChest(Mathf.Min(shown, size));
                _app.Audio.Play(Sfx.CoinTick);
                Haptics.Tap();
                float w1 = ChestFillWidth(Mathf.Min(shown, size));
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.26f)
                {
                    _chestFill.sizeDelta = new Vector2(Mathf.Lerp(w0, w1, Ease.OutCubic(t)), _chestFill.sizeDelta.y);
                    _chestStar.localScale = Vector3.one * (1f + 0.45f * Mathf.Sin(t * Mathf.PI));
                    yield return null;
                }
                _chestFill.sizeDelta = new Vector2(w1, _chestFill.sizeDelta.y);
                _chestStar.localScale = Vector3.one;
            }
            if (result.ChestCoins <= 0) yield break;
            if (_app.States.Current != AppState.LevelComplete) { _coinDisplay = -1; Refresh(); yield break; }

            // Full: the chest rattles, then bursts open in the reveal.
            _chestIdle.enabled = false;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
            {
                _chestIcon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 8f) * 12f * (1f - t * 0.5f));
                _chestIcon.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            _chestIcon.localRotation = Quaternion.identity;
            _chestIcon.localScale = Vector3.one;
            string message = Loc.T("Star chest opened!");
            if (!HasRewardBox("chest"))
            {
                _app.Audio.Play(Sfx.Coins);
                Toast(message);
                _coinDisplay = -1;
                Refresh();
            }
            else yield return RevealRoutine("chest", message, result.ChestCoins);
            ShowChest(shown - size);
        }

        /// <summary>
        /// The win screen's show: the ribbon and the conductor pop in under confetti, the earned stars stamp down one
        /// by one, the reward counts up and flies to the counter, the chest bar fills, and the video offer to double
        /// the reward pops up last.
        /// </summary>
        private IEnumerator Celebrate(LevelResult result)
        {
            int earned = result.Stars;
            for (int i = 0; i < 3; i++)
            {
                _winStars[i].sprite = UiKit.Icon("star_off");
                // An empty slot reads as a dim navy star against the sunny hall.
                _winStars[i].color = new Color(0.30f, 0.36f, 0.62f, 0.85f);
                _winStars[i].enabled = true;
                if (_winStarSpins[i] != null) _winStarSpins[i].gameObject.SetActive(false);
                _winStars[i].rectTransform.localScale = Vector3.one;
            }
            if (GameSettings.ReducedMotion)
            {
                for (int i = 0; i < earned; i++) LandStar(i);
                SetWinCoins(_winReward);
                int after = result.ChestBefore + result.NewStars;
                ShowChest(result.ChestCoins > 0 ? after - ChestSize : after);
                if (result.ChestCoins > 0) { _app.Audio.Play(Sfx.Coins); Toast(Loc.T("Star chest opened!")); }
                ShowDoubleOffer();
                yield break;
            }
            SetWinCoins(0);
            _winRibbon.localScale = Vector3.zero;
            _winHero.localScale = Vector3.zero;
            StartCoroutine(Sparkles(_winCard, new Vector2(0f, _winCard.rect.height * 0.5f - WinHeroY + 60f), true));
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                _winHero.localScale = Vector3.one * Ease.OutBack(t);
                _winRibbon.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01(t * 1.4f - 0.2f));
                yield return null;
            }
            _winHero.localScale = Vector3.one;
            _winRibbon.localScale = Vector3.one;

            // Each earned star drops from big onto its slot with a stamp, a sparkle burst and a little shake.
            for (int i = 0; i < earned && i < 3; i++)
            {
                yield return new WaitForSecondsRealtime(0.08f);
                RectTransform rt = _winStars[i].rectTransform;
                LandStar(i);
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.18f)
                {
                    rt.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, Ease.InCubic(t));
                    yield return null;
                }
                _app.Audio.Play(Sfx.Star);
                _app.Audio.Play(Sfx.StarStamp);
                Haptics.Tap();
                if (_winStarSpins[i] != null) _winStarSpins[i].Spin(2f);
                StartCoroutine(StarBurst(rt.position));
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.16f)
                {
                    float wave = Mathf.Sin(t * Mathf.PI);
                    rt.localScale = new Vector3(1f + 0.14f * wave, 1f - 0.10f * wave, 1f);
                    _winStage.anchoredPosition = new Vector2(Mathf.Sin(t * Mathf.PI * 6f) * 7f * (1f - t), 0f);
                    yield return null;
                }
                rt.localScale = Vector3.one;
                _winStage.anchoredPosition = Vector2.zero;
            }

            // The reward counts up on its chip, then flies coin by coin to the counter.
            yield return CountWinCoins(0, _winReward, 0.55f);
            if (_app.States.Current != AppState.LevelComplete) { _coinDisplay = -1; Refresh(); yield break; }
            yield return FlyCoins(_winReward);
            _coinDisplay = result.ChestCoins > 0 ? Mathf.Max(0, _app.Services.Economy.Coins - result.ChestCoins) : -1;
            Refresh();
            if (result.NewStars > 0) yield return FillChest(result);
            if (_app.States.Current != AppState.LevelComplete) yield break;
            ShowDoubleOffer();
        }

        /// <summary>An earned star: the turning 3D one where its sheet exists, else the flat gold star.</summary>
        private void LandStar(int i)
        {
            bool spin = _winStarSpins[i] != null;
            _winStars[i].sprite = UiKit.Icon("star");
            _winStars[i].color = Color.white;
            // Image.enabled rather than SetActive: the 3D star is a child of the flat one.
            _winStars[i].enabled = !spin;
            if (spin) _winStarSpins[i].gameObject.SetActive(true);
        }

        private IEnumerator CountWinCoins(int from, int to, float seconds)
        {
            int last = from;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                int value = Mathf.RoundToInt(Mathf.Lerp(from, to, Ease.OutCubic(t)));
                if (value != last)
                {
                    SetWinCoins(value);
                    if (Time.frameCount % 3 == 0) _app.Audio.Play(Sfx.CoinTick);
                    last = value;
                }
                _winChip.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            SetWinCoins(to);
            _winChip.rectTransform.localScale = Vector3.one;
        }

        /// <summary>The video offer to double the level's coins pops up once the show is over, if a video is ready.</summary>
        private void ShowDoubleOffer()
        {
            if (_winReward <= 0 || !_app.Services.AdsCoordinator.IsRewardedReady) return;
            _winDoubleAmount.text = "+" + Loc.Number(_winReward * 2);
            _winAdButton.gameObject.SetActive(true);
            StartCoroutine(PopUp(_winAdButton.transform, 0.3f));
        }

        private static IEnumerator PopUp(Transform target, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                if (target == null) yield break;
                target.localScale = Vector3.one * Ease.OutBack(t);
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }

        /// <summary>A watched video pays the level's coins once more; the chip counts up to the doubled amount.</summary>
        private void OnDoubleReward()
        {
            int extra = _winReward;
            if (extra <= 0) return;
            _app.Services.AdsCoordinator.RequestRewarded(() => _app.Services.Economy.AddCoins(extra), ok =>
            {
                if (!ok) { Toast("No ad available right now"); return; }
                _winAdButton.gameObject.SetActive(false);
                if (!isActiveAndEnabled || _app.States.Current != AppState.LevelComplete) { Refresh(); return; }
                StartCoroutine(DoubleRoutine(extra));
            });
        }

        private IEnumerator DoubleRoutine(int extra)
        {
            _coinDisplay = Mathf.Max(0, _app.Services.Economy.Coins - extra);
            Refresh();
            _app.Audio.Play(Sfx.Coins);
            yield return CountWinCoins(_winReward, _winReward + extra, 0.5f);
            _winReward += extra;
            yield return FlyCoins(extra);
            _coinDisplay = -1;
            Refresh();
        }

        private readonly System.Collections.Generic.List<GameObject> _flying = new System.Collections.Generic.List<GameObject>();

        private Image Floating(string icon, Vector3 position, float size)
        {
            Image img = UiKit.AddIcon(_root.parent, icon, size);
            img.rectTransform.position = position;
            _flying.Add(img.gameObject);
            return img;
        }

        /// <summary>A coin for the reward flight: the tumbling 3D coin when its sheet exists, else the flat icon.</summary>
        private RectTransform FloatingCoin(Vector3 position, float size)
        {
            FlipBook spin = UiKit.MakeFlipBook(_root.parent, "coin_spin", size * 1.15f);
            if (spin == null) return Floating("coin", position, size).rectTransform;
            spin.Loop = true;
            spin.TurnsPerSecond = UnityEngine.Random.Range(1.6f, 2.4f);
            var rt = (RectTransform)spin.transform;
            rt.position = position;
            _flying.Add(spin.gameObject);
            return rt;
        }

        /// <summary>Little stars fly out of a win star as it lands.</summary>
        private IEnumerator StarBurst(Vector3 centre)
        {
            const int count = 8;
            float unit = _root.lossyScale.x;
            var pieces = new Image[count];
            var dirs = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float a = (i + 0.5f) / count * Mathf.PI * 2f;
                dirs[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (150f + (i % 2) * 60f) * unit;
                pieces[i] = Floating("star", centre, 46f);
            }
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
            {
                float e = Ease.OutCubic(t);
                for (int i = 0; i < count; i++)
                {
                    if (pieces[i] == null) yield break;
                    pieces[i].rectTransform.position = centre + (Vector3)(dirs[i] * e);
                    pieces[i].rectTransform.localScale = Vector3.one * (1f - t);
                    pieces[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 180f);
                }
                yield return null;
            }
            foreach (Image piece in pieces) if (piece != null) Destroy(piece.gameObject);
        }

        /// <summary>Coins fly from the reward chip up to the win screen's counter, which counts up as they land.</summary>
        private IEnumerator FlyCoins(int amount)
        {
            const int count = 9;
            float unit = _root.lossyScale.x;
            Vector3 from = _winCoins.rectTransform.position;
            Vector3 to = _winBankHolder.position + new Vector3(-_winBankHolder.rect.width * 0.36f * unit, 0f, 0f);
            _app.Audio.Play(Sfx.Coins);
            for (int i = 0; i < count; i++)
            {
                // The amount is shared out over the coins, the remainder on the first ones.
                int share = amount / count + (i < amount % count ? 1 : 0);
                StartCoroutine(FlyCoin(from, to, i * 0.06f, unit, share));
            }
            yield return new WaitForSecondsRealtime(0.7f + count * 0.06f);
        }

        private IEnumerator FlyCoin(Vector3 from, Vector3 to, float delay, float unit, int share)
        {
            RectTransform coinRect = FloatingCoin(from, 78f);
            GameObject coin = coinRect.gameObject;
            coinRect.localScale = Vector3.zero;
            Vector3 scatter = from + new Vector3(UnityEngine.Random.Range(-170f, 170f), UnityEngine.Random.Range(-60f, 110f), 0f) * unit;
            yield return new WaitForSecondsRealtime(delay);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
            {
                if (coin == null) yield break;
                coinRect.position = Vector3.LerpUnclamped(from, scatter, Ease.OutCubic(t));
                coinRect.localScale = Vector3.one * Ease.OutBack(t);
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.42f)
            {
                if (coin == null) yield break;
                float e = Ease.InCubic(t);
                coinRect.position = Vector3.LerpUnclamped(scatter, to, e);
                coinRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, e);
                yield return null;
            }
            if (coin == null) yield break;
            Destroy(coin.gameObject);
            _app.Audio.Play(Sfx.CoinTick);
            Haptics.Tap();
            if (_coinDisplay >= 0)
            {
                _coinDisplay = Mathf.Min(_coinDisplay + share, _app.Services.Economy.Coins);
                _winBank.text = Loc.Number(_coinDisplay);
            }
            RectTransform pill = _winBankHolder;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.12f)
            {
                pill.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.12f);
                yield return null;
            }
            pill.localScale = Vector3.one;
        }

        private void ShowLose(LoseReason reason)
        {
            _loseTitle.text = Loc.T(reason == LoseReason.OutOfMoves ? "Out of Moves" : "Station Jammed");
            // One short line: the offers below say what can be done about it.
            _loseReason.text = Loc.T(reason == LoseReason.OutOfMoves
                ? "No moves left"
                : (_app.Game.Board != null && _app.Game.Board.State.HasSchedule
                    ? "No train for the passengers in front"
                    : "No passenger can reach a platform."));
            Refresh();
            if (!GameSettings.ReducedMotion && isActiveAndEnabled) StartCoroutine(LoseIntro());
        }

        // ------------------------------------------------------------------ small widgets

        public void SetTutorialText(string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            _tutorialBanner.SetActive(show);
            if (show) _tutorialText.text = Loc.T(text);
        }

        public void SetPointer(bool on, Vector3 world)
        {
            _pointerOn = on;
            _pointerWorld = world;
            if (_pointer.gameObject.activeSelf != on) _pointer.gameObject.SetActive(on);
        }

        public void Toast(string message)
        {
            _toastText.text = Loc.T(message);
            _toastUntil = Time.unscaledTime + 2.2f;
        }

        /// <summary>The camera the UI is drawn with: none for the usual overlay canvas.</summary>
        private Camera UiCamera
        {
            get
            {
                Canvas canvas = _canvasRect != null ? _canvasRect.GetComponent<Canvas>() : null;
                return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            }
        }

        // ------------------------------------------------------------------ bench notice

        private RectTransform _benchNotice;
        private CanvasGroup _benchNoticeGroup;
        private Text _benchNoticeText;
        private float _benchNoticeStart = -10f;
        private const float BenchNoticeTime = 2.0f;

        /// <summary>
        /// A refused tap explains itself where the player is looking: a red speech plate pops up over the bench.
        /// Without a bench in the level the message falls back to the toast.
        /// </summary>
        public void BenchNotice(string message)
        {
            if (!_app.Station.HasBench) { Toast(message); return; }
            if (_benchNotice == null)
            {
                _benchNotice = UiKit.MakeRect("BenchNotice", _labelLayer);
                UiKit.Place(_benchNotice, 0.5f, 0.5f, 0f, 0f, 700f, 104f);
                _benchNoticeGroup = _benchNotice.gameObject.AddComponent<CanvasGroup>();
                _benchNoticeGroup.blocksRaycasts = false;
                _benchNoticeGroup.interactable = false;
                Image rim = UiKit.MakeImage(_benchNotice, "Rim", UiPremium.Pill, Color.white);
                UiKit.Stretch(rim.rectTransform);
                var shadow = rim.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.25f, 0.02f, 0.05f, 0.45f);
                shadow.effectDistance = new Vector2(0f, -7f);
                Image plate = UiKit.MakeImage(_benchNotice, "Plate", UiPremium.Pill, new Color(0.90f, 0.20f, 0.26f));
                UiKit.Stretch(plate.rectTransform, 6f, 6f, 6f, 6f);
                Image badge = UiKit.MakeImage(_benchNotice, "Badge", UiKit.Circle, Color.white);
                UiKit.Place(badge.rectTransform, 0f, 0.5f, 16f, 0f, 72f, 72f);
                Text mark = UiPremium.Heading(badge.transform, "!", 54, new Color(0.90f, 0.20f, 0.26f), new Color(1f, 1f, 1f, 0f));
                UiKit.Stretch(mark.rectTransform, 0f, 2f, 0f, 0f);
                _benchNoticeText = UiPremium.Heading(_benchNotice, "", 36, Color.white, new Color(0.42f, 0.03f, 0.07f, 0.95f));
                UiKit.Stretch(_benchNoticeText.rectTransform, 100f, 8f, 28f, 8f);
                UiKit.OneLine(_benchNoticeText, 36, 20);
            }
            _benchNoticeText.text = Loc.T(message);
            _benchNoticeStart = Time.unscaledTime;
            _benchNotice.gameObject.SetActive(true);
        }

        private void AnimateBenchNotice()
        {
            if (_benchNotice == null || !_benchNotice.gameObject.activeSelf) return;
            float t = Time.unscaledTime - _benchNoticeStart;
            Vector2 local;
            if (t > BenchNoticeTime || _app.States.Current != AppState.Playing || !WorldToCanvas(_app.Station.BenchAnchor, out local))
            {
                _benchNotice.gameObject.SetActive(false);
                return;
            }
            // Pops in with a little overshoot, wobbles once like a head shake, then fades.
            float pop = Mathf.Clamp01(t / 0.22f);
            float scale = GameSettings.ReducedMotion ? 1f : 1f + 0.18f * Mathf.Sin(pop * Mathf.PI) * (1f - pop) + (pop - 1f) * 0.4f * (1f - pop);
            float wobble = GameSettings.ReducedMotion || t > 0.5f ? 0f : Mathf.Sin(t * 42f) * 9f * (1f - t / 0.5f);
            _benchNotice.anchoredPosition = new Vector2(Mathf.Clamp(local.x, -170f, 170f) + wobble, local.y);
            _benchNotice.localScale = Vector3.one * Mathf.Max(0.2f, pop < 1f ? Mathf.Lerp(0.6f, 1f, pop) * scale : 1f);
            _benchNoticeGroup.alpha = Mathf.Clamp01((BenchNoticeTime - t) / 0.3f);
        }

        private bool WorldToCanvas(Vector3 world, out Vector2 local)
        {
            Vector3 screen = _app.Station.Cam.WorldToScreenPoint(world);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, UiCamera, out local);
        }

        private void LateUpdate()
        {
            // The safe area can settle after launch: keep the home map out to the screen's edges.
            if (_levels != null && _levels.activeSelf) FitLevelsToScreen();
            if (_app == null) return;
            float remaining = _toastUntil - Time.unscaledTime;
            _toastGroup.alpha = Mathf.Clamp01(remaining / 0.3f);
            AnimateBenchNotice();

            Vector2 local;
            if (_pointerOn && WorldToCanvas(_pointerWorld, out local))
            {
                _pointer.anchoredPosition = local;
                // The arm reaches in from the nearer screen edge, never across the other queue.
                _pointer.localScale = new Vector3(local.x < 0f ? -1f : 1f, 1f, 1f);
                AnimatePointer();
            }

            // Platform captions (lock condition, uses left, express) follow their platforms.
            int used = 0;
            if (_labelLayer.gameObject.activeSelf)
            {
                List<PlatformView> platforms = _app.Station.Platforms;
                for (int i = 0; i < platforms.Count; i++)
                {
                    string caption = platforms[i].Label;
                    if (string.IsNullOrEmpty(caption) || !WorldToCanvas(platforms[i].LabelAnchor, out local)) continue;
                    Text label = used < _labels.Count ? _labels[used] : NewLabel();
                    used++;
                    if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
                    if (label.text != caption) label.text = caption;
                    label.rectTransform.anchoredPosition = local;
                }
            }
            if (_labelLayer.gameObject.activeSelf)
            {
                StationView station = _app.Station;
                for (int q = 0; q < station.GateLaneCount; q++)
                {
                    string caption = station.GateLabel(q);
                    if (caption == null || !WorldToCanvas(station.GateAnchor(q), out local)) continue;
                    Text label = used < _labels.Count ? _labels[used] : NewLabel();
                    used++;
                    if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
                    if (label.text != caption) label.text = caption;
                    label.rectTransform.anchoredPosition = local;
                }
            }
            // Long queues: a badge with how many more wait behind the last passenger on screen.
            int tails = 0;
            if (_labelLayer.gameObject.activeSelf)
            {
                StationView station = _app.Station;
                for (int q = 0; q < station.TailLaneCount; q++)
                {
                    string caption = station.TailLabel(q);
                    if (caption == null || !WorldToCanvas(station.TailAnchor(q), out local)) continue;
                    Text badge = tails < _tailBadges.Count ? _tailBadges[tails] : NewTailBadge();
                    tails++;
                    GameObject plate = badge.transform.parent.gameObject;
                    if (!plate.activeSelf) plate.SetActive(true);
                    if (badge.text != caption) badge.text = caption;
                    ((RectTransform)plate.transform).anchoredPosition = local;
                }
            }
            for (int i = tails; i < _tailBadges.Count; i++)
            {
                GameObject plate = _tailBadges[i].transform.parent.gameObject;
                if (plate.activeSelf) plate.SetActive(false);
            }
            for (int i = used; i < _labels.Count; i++)
                if (_labels[i].gameObject.activeSelf) _labels[i].gameObject.SetActive(false);
        }

        private readonly List<Text> _tailBadges = new List<Text>();

        /// <summary>A small dark pill ("+5") that sits at the back of a long queue.</summary>
        private Text NewTailBadge()
        {
            Image plate = UiKit.MakeImage(_labelLayer, "QueueTail", UiPremium.Pill, new Color(0.10f, 0.17f, 0.38f, 0.92f));
            UiKit.Place(plate.rectTransform, 0.5f, 0.5f, 0f, 0f, 104f, 58f);
            var shadow = plate.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0.02f, 0.10f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -4f);
            Text text = UiPremium.Heading(plate.transform, "", 36, Color.white, new Color(0.03f, 0.06f, 0.20f, 0.95f));
            UiKit.Stretch(text.rectTransform, 6f, 2f, 6f, 4f);
            text.raycastTarget = false;
            plate.raycastTarget = false;
            _tailBadges.Add(text);
            return text;
        }

        private Text NewLabel()
        {
            Text label = UiKit.MakeText(_labelLayer, "", 28, Palette.UiInk);
            UiKit.Place(label.rectTransform, 0.5f, 0.5f, 0f, 0f, 320f, 80f);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            _labels.Add(label);
            return label;
        }
    }
}
