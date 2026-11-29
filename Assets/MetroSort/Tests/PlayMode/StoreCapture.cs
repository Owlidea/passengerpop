using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MetroSort.Economy;
using MetroSort.Game;
using MetroSort.Persistence;
using MetroSort.Puzzle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MetroSort.Tests
{
    /// <summary>
    /// Renders the running game off screen at a phone's size. The camera keeps the render texture for the whole
    /// capture (so the station frames itself for the phone's aspect) and every root canvas is moved onto the camera
    /// (so the UI lays itself out for the texture). ScreenShape tells the safe area and canvas scaler the same size.
    /// </summary>
    internal sealed class OffscreenRenderer
    {
        private readonly int _w, _h;
        private readonly RenderTexture _rt;
        private readonly Texture2D _tex;

        public OffscreenRenderer(int width, int height, int insetTop, int insetBottom)
        {
            _w = width;
            _h = height;
            ScreenShape.Override = new Vector2Int(width, height);
            ScreenShape.OverrideInsets = new Vector2Int(insetTop, insetBottom);
            _rt = new RenderTexture(width, height, 24);
            _rt.antiAliasing = 4;
            _tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        }

        /// <summary>Points the game's camera at the texture and its canvases at the camera. Call every frame.</summary>
        public void Attach()
        {
            if (GameApp.Instance == null) return;
            Camera cam = GameApp.Instance.Station.Cam;
            cam.targetTexture = _rt;
            foreach (Canvas c in Object.FindObjectsByType<Canvas>())
            {
                if (!c.isRootCanvas || (c.renderMode == RenderMode.ScreenSpaceCamera && c.worldCamera == cam)) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 1f + 0.002f * Mathf.Clamp(100 - c.sortingOrder, 0, 200);
            }
        }

        /// <summary>Renders the current frame. WaitForEndOfFrame never resumes in batch mode, so this renders by hand.</summary>
        public Texture2D Grab()
        {
            Attach();
            Camera cam = GameApp.Instance.Station.Cam;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, _w, _h), 0, 0);
            _tex.Apply();
            RenderTexture.active = null;
            return _tex;
        }

        public void Dispose()
        {
            if (GameApp.Instance != null) GameApp.Instance.Station.Cam.targetTexture = null;
            ScreenShape.Override = null;
            _rt.Release();
            Object.Destroy(_rt);
            Object.Destroy(_tex);
        }
    }

    internal static class CaptureGame
    {
        /// <summary>A player well into the game: levels below <paramref name="reached"/> won with stars, coins to spend.</summary>
        public static GameApp Boot(string language, int reached)
        {
            var store = new InMemoryFileStore();
            SaveData data = SaveData.CreateNew(new EconomyConfig());
            data.Language = language;
            data.HighestUnlocked = reached;
            data.Coins = 2350;
            data.Boosters = new[] { 3, 2, 1, 2 };
            for (int n = 1; n < reached; n++) data.Stars[n] = n % 5 == 0 ? 2 : 3;
            store.Write(SaveManager.FileName, data.ToJson());
            GameApp app = GameApp.Create(store);
            GameSettings.FastTrains = false;
            return app;
        }

        public static void Call(object target, string method, params object[] args)
        {
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(target, args);
        }

        public static object Field(object target, string name)
        {
            return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }

        /// <summary>Closes the starter offer popup if the menu opened it.</summary>
        public static void CloseStarterPopup(GameApp app)
        {
            var popup = Field(app.UI, "_starterPopup") as GameObject;
            if (popup != null && popup.activeSelf) Call(app.UI, "CloseStarterPopup");
        }

        /// <summary>The next move along the solver's best line (or the tutorial's guided move).</summary>
        public static bool NextMove(GameApp app, out Move move)
        {
            if (app.Tutorial.IsGuiding)
            {
                move = app.Tutorial.Expected;
                return true;
            }
            return PuzzleSolver.TryGetHint(app.Game.Board.State, out move, 60000);
        }
    }

    /// <summary>
    /// Every game language at the App Store's iPhone 6.9" size (1320 x 2868, with the Dynamic Island and home
    /// indicator insets): the menu, a level as it starts and while it is played, the win card, the shop, the level
    /// map and the settings card. Clean frames (no headline text) for the store artist, and a check that long
    /// translations fit. Files: Logs/store/lang/&lt;lang&gt;_&lt;screen&gt;.png.
    /// Run: -runTests -testPlatform PlayMode -testFilter MetroSort.Tests.LanguageShots
    /// </summary>
    [Explicit]
    public class LanguageShots
    {
        private const int W = 1320, H = 2868;
        private static string Dir { get { return Path.Combine(Directory.GetCurrentDirectory(), "Logs", "store", "lang"); } }
        private OffscreenRenderer _out;

        private IEnumerator Shot(string name, float settle)
        {
            float until = Time.realtimeSinceStartup + settle;
            while (Time.realtimeSinceStartup < until)
            {
                _out.Attach();
                yield return null;
            }
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), _out.Grab().EncodeToPNG());
            Debug.Log("LANGSHOT " + name);
        }

        private IEnumerator Moves(GameApp app, int count, float pace)
        {
            for (int i = 0; i < count && app.Game.Board.Status == GameStatus.Playing; i++)
            {
                Move m;
                if (!CaptureGame.NextMove(app, out m)) break;
                for (int w = 0; w < 600 && app.Game.TryMove(m) == MoveError.PlatformBusy; w++)
                {
                    _out.Attach();
                    yield return null;
                }
                float until = Time.realtimeSinceStartup + pace;
                while (Time.realtimeSinceStartup < until)
                {
                    _out.Attach();
                    yield return null;
                }
            }
        }

        private IEnumerator Language(string language)
        {
            GameApp app = CaptureGame.Boot(language, 25);
            _out.Attach();
            yield return null;
            string k = language + "_";

            CaptureGame.CloseStarterPopup(app);
            yield return Shot(k + "1_menu", 1.6f);

            app.Game.StartLevel(24);
            yield return Shot(k + "2_level_start", 3.2f);
            yield return Moves(app, 6, 0.5f);
            yield return Shot(k + "3_level_play", 0.4f);

            app.Game.StartLevel(4);
            yield return Moves(app, 200, 0.35f);
            yield return Shot(k + "4_win", 7.5f);

            app.GoToMenu();
            CaptureGame.CloseStarterPopup(app);
            CaptureGame.Call(app.UI, "OpenShop");
            yield return Shot(k + "5_shop", 1.0f);
            var shop = (GameObject)CaptureGame.Field(app.UI, "_shop");
            shop.SetActive(false);

            app.UI.OpenLevels();
            yield return Shot(k + "6_levels", 1.0f);
            ((GameObject)CaptureGame.Field(app.UI, "_levels")).SetActive(false);

            app.UI.OpenSettings(false);
            yield return Shot(k + "7_settings", 1.0f);

            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator CaptureEveryLanguage()
        {
            _out = new OffscreenRenderer(W, H, 186, 102);
            try
            {
                foreach (string language in Loc.Languages) yield return Language(language);
            }
            finally
            {
                _out.Dispose();
                Loc.Init(Loc.English);
            }
        }
    }

    /// <summary>
    /// Raw footage for the App Store preview video: the game at 886 x 1920 (the iPhone preview size) on a fixed 30 fps
    /// clock (Time.captureFramerate), so frames are evenly spaced however slow the machine is. Clips per language:
    /// the menu into a level, and two levels solved to their win cards. Frames go to
    /// Logs/preview/&lt;clip&gt;/NNNNN.jpg; Tools/store/preview_encode.sh turns them into H.264 clips.
    /// Run: -runTests -testPlatform PlayMode -testFilter MetroSort.Tests.PreviewCapture
    /// </summary>
    [Explicit]
    public class PreviewCapture
    {
        private const int W = 886, H = 1920, Fps = 30;
        private static string Root { get { return Path.Combine(Directory.GetCurrentDirectory(), "Logs", "preview"); } }
        private OffscreenRenderer _out;
        private string _dir;
        private int _frame;

        private void Begin(string clip)
        {
            _dir = Path.Combine(Root, clip);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            _frame = 0;
        }

        private void Grab()
        {
            if (_dir == null) { _out.Attach(); return; }
            File.WriteAllBytes(Path.Combine(_dir, _frame.ToString("00000") + ".jpg"), _out.Grab().EncodeToJPG(93));
            _frame++;
        }

        private IEnumerator Frames(float seconds)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(seconds * Fps));
            for (int i = 0; i < count; i++)
            {
                yield return null;
                Grab();
            }
        }

        /// <summary>Plays along the best line at a calm player's pace (game time, so the clock stays at 30 fps).</summary>
        private IEnumerator Play(GameApp app, float pace, int maxMoves)
        {
            for (int i = 0; i < maxMoves && app.Game.Board.Status == GameStatus.Playing; i++)
            {
                Move m;
                if (!CaptureGame.NextMove(app, out m)) break;
                for (int w = 0; w < 600 && app.Game.TryMove(m) == MoveError.PlatformBusy; w++) yield return Frames(1f / Fps);
                yield return Frames(pace);
            }
        }

        private IEnumerator Clips(string language)
        {
            _dir = null;
            GameApp app = CaptureGame.Boot(language, 25);
            yield return Frames(0.2f);
            CaptureGame.CloseStarterPopup(app);

            Begin(language + "_1_menu_to_level");
            yield return Frames(2.5f);
            app.Game.StartLevel(12);
            yield return Frames(2.8f);
            yield return Play(app, 0.5f, 10);
            yield return Frames(1f);

            Begin(language + "_2_win");
            app.Game.StartLevel(24);
            yield return Frames(2.6f);
            yield return Play(app, 0.42f, 200);
            yield return Frames(5f);

            Begin(language + "_3_level20");
            app.Game.StartLevel(20);
            yield return Frames(2.4f);
            yield return Play(app, 0.45f, 200);
            yield return Frames(3.5f);
            _dir = null;

            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }

        [UnityTest]
        [Timeout(7200000)]
        public IEnumerator CaptureClips()
        {
            Time.captureFramerate = Fps;
            _out = new OffscreenRenderer(W, H, 125, 69);
            try
            {
                foreach (string language in new[] { Loc.English, Loc.Turkish }) yield return Clips(language);
            }
            finally
            {
                Time.captureFramerate = 0;
                _out.Dispose();
                Loc.Init(Loc.English);
            }
        }
    }
}
