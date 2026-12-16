using UnityEngine;
using UnityEngine.UI;
using RailRush.Core;

namespace RailRush.UI
{
    /// <summary>
    /// In-game HUD: score, best, distance, coin count, power-up timers and the
    /// pause button. Event-driven for score and coins, polled only for the timers.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        GameManager game;

        GameObject root;
        Text scoreText;
        Text bestText;
        Text coinText;
        Text distanceText;
        Text toastText;

        GameObject magnetRow;
        GameObject jetpackRow;
        GameObject multiplierRow;
        Image magnetFill;
        Image jetpackFill;
        Image multiplierFill;

        UiButton pauseButton;
        float toastTimer;

        const float BarWidth = 260f;

        public void Build(GameManager gameManager, System.Action onPause)
        {
            game = gameManager;

            Canvas canvas = UiTheme.CreateCanvas("HUD", 50);
            canvas.transform.SetParent(transform, false);

            root = UiTheme.Rect(canvas.transform, "HudRoot").gameObject;
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            scoreText = UiTheme.Label(root.transform, "Score", "0", 72, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -54f), new Vector2(600f, 100f), TextAnchor.UpperLeft);

            bestText = UiTheme.Label(root.transform, "Best", "BEST 0", 32, UiTheme.Muted,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -132f), new Vector2(500f, 50f), TextAnchor.UpperLeft);

            distanceText = UiTheme.Label(root.transform, "Distance", "0 m", 34, new Color(1f, 1f, 1f, 0.8f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -180f), new Vector2(400f, 50f), TextAnchor.UpperLeft);

            UiTheme.Box(root.transform, "CoinIcon", UiTheme.Gold, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-176f, -62f), new Vector2(34f, 34f));

            coinText = UiTheme.Label(root.transform, "Coins", "0", 58, UiTheme.Gold,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-70f, -50f), new Vector2(300f, 80f), TextAnchor.UpperRight);

            BuildPowerRows();

            pauseButton = UiTheme.Button(root.transform, "PauseButton", "II", new Vector2(1f, 1f),
                new Vector2(-64f, -140f), new Vector2(84f, 84f), new Color(1f, 1f, 1f, 0.16f), onPause, 34);

            toastText = UiTheme.Label(root.transform, "Toast", string.Empty, 44, UiTheme.Good,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1200f, 80f));

            game.ScoreChanged += OnScoreChanged;
            game.CoinsChanged += OnCoinsChanged;

            SetVisible(false);
        }

        void BuildPowerRows()
        {
            magnetRow = BuildRow("Magnet", UiTheme.Danger, -250f, out magnetFill);
            multiplierRow = BuildRow("Score x2", UiTheme.Good, -300f, out multiplierFill);
            jetpackRow = BuildRow("Jetpack", UiTheme.Accent, -350f, out jetpackFill);
        }

        GameObject BuildRow(string label, Color color, float y, out Image fill)
        {
            RectTransform row = UiTheme.Rect(root.transform, "Row_" + label);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(0f, 1f);
            row.pivot = new Vector2(0f, 0.5f);
            row.anchoredPosition = new Vector2(68f, y);
            row.sizeDelta = new Vector2(BarWidth + 200f, 34f);

            UiTheme.Label(row, "Label", label, 26, color, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(180f, 30f), TextAnchor.MiddleLeft);

            Image background = UiTheme.Box(row, "Bg", new Color(1f, 1f, 1f, 0.16f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(190f, 0f), new Vector2(BarWidth, 14f));

            fill = UiTheme.Box(background.transform, "Fill", color, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(BarWidth, 14f));

            row.gameObject.SetActive(false);
            return row.gameObject;
        }

        void OnDestroy()
        {
            if (game == null) return;
            game.ScoreChanged -= OnScoreChanged;
            game.CoinsChanged -= OnCoinsChanged;
        }

        public void SetVisible(bool visible)
        {
            if (root != null) root.SetActive(visible);
        }

        public void ShowToast(string message)
        {
            if (toastText == null) return;
            toastText.text = message;
            toastTimer = 2.2f;
        }

        void OnScoreChanged(int score)
        {
            if (scoreText != null) scoreText.text = score.ToString();
        }

        void OnCoinsChanged(int coins)
        {
            if (coinText != null) coinText.text = coins.ToString();
        }

        void Update()
        {
            if (game == null) return;

            if (bestText != null) bestText.text = "BEST " + game.Save.highScore;

            if (distanceText != null)
            {
                distanceText.text = Mathf.FloorToInt(game.Distance) + " m   ·   " + Mathf.RoundToInt(game.Speed) + " m/s";
            }

            if (game.PowerUps != null)
            {
                UpdateRow(magnetRow, magnetFill, PowerUpType.Magnet);
                UpdateRow(multiplierRow, multiplierFill, PowerUpType.ScoreMultiplier);
                UpdateRow(jetpackRow, jetpackFill, PowerUpType.Jetpack);
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastText != null)
                {
                    Color color = toastText.color;
                    color.a = Mathf.Clamp01(toastTimer);
                    toastText.color = color;
                }
            }
            else if (toastText != null && toastText.text.Length > 0)
            {
                toastText.text = string.Empty;
            }
        }

        void UpdateRow(GameObject row, Image fill, PowerUpType type)
        {
            if (row == null || fill == null || game.PowerUps == null) return;

            float fraction = game.PowerUps.Fraction(type);
            bool active = fraction > 0f;

            if (row.activeSelf != active) row.SetActive(active);
            if (!active) return;

            Vector2 size = fill.rectTransform.sizeDelta;
            size.x = BarWidth * fraction;
            fill.rectTransform.sizeDelta = size;
        }
    }
}
