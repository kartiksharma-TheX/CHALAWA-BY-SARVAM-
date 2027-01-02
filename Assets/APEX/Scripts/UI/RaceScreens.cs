using System;
using UnityEngine;
using UnityEngine.UI;
using Apex.Core;
using Apex.Racing;

namespace Apex.UI
{
    /// <summary>Pause overlay and race results screen.</summary>
    public static class RaceScreens
    {
        public static GameObject BuildPauseMenu(UIManager ui, Action onResume, Action onRestart, Action onQuitToMenu)
        {
            var panel = ui.MakePanel("PauseMenu", new Color(0.02f, 0.02f, 0.03f, 0.82f));
            var title = panel.AddText("Paused", "PAUSED", 90, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Anchor(panel, (RectTransform)title.transform, new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(700f, 120f));

            // AddButton already anchors to screen centre and honours the offset — do not re-anchor.
            panel.AddButton("Resume", "RESUME", new Vector2(0f, 120f), new Vector2(480f, 84f), onResume, new Color(0.72f, 0.08f, 0.08f), 34);
            panel.AddButton("Restart", "RESTART RACE", new Vector2(0f, 10f), new Vector2(480f, 84f), onRestart, null, 34);
            panel.AddButton("Quit", "QUIT TO MENU", new Vector2(0f, -100f), new Vector2(480f, 84f), onQuitToMenu, null, 34);
            return panel.GameObject;
        }

        public static GameObject BuildResults(UIManager ui, RaceResult result, Action onRetry, Action onNext, Action onMainMenu)
        {
            var panel = ui.MakePanel("Results", new Color(0.02f, 0.02f, 0.035f, 0.92f));
            bool won = result.PlayerPosition == 1 && result.ObjectiveMet;
            string headline = won ? "VICTORY" : (result.ObjectiveMet ? "OBJECTIVE MET" : "FINISHED");
            string sub = result.PlayerPosition > 0 ? $"P{result.PlayerPosition}" : "DNF";

            var head = panel.AddText("Headline", headline, 110, TextAnchor.MiddleCenter,
                won ? new Color(1f, 0.78f, 0.15f) : Color.white, FontStyle.Bold);
            Anchor(panel, (RectTransform)head.transform, new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(1100f, 150f));
            var pos = panel.AddText("Position", sub, 80, TextAnchor.MiddleCenter, new Color(0.9f, 0.2f, 0.16f), FontStyle.Bold);
            Anchor(panel, (RectTransform)pos.transform, new Vector2(0.5f, 0.655f), Vector2.zero, new Vector2(400f, 100f));

            string bestLap = result.BestLap > 0f ? HUDScreen.FormatTime(result.BestLap) : "--:--.---";
            var stats = panel.AddText("Stats",
                $"TOTAL TIME    {HUDScreen.FormatTime(result.TotalTime)}\n" +
                $"BEST LAP      {bestLap}\n\n" +
                $"+{result.XpEarned} XP\n" +
                $"+{result.CreditsEarned:N0} CREDITS",
                34, TextAnchor.MiddleCenter, new Color(0.88f, 0.88f, 0.92f));
            Anchor(panel, (RectTransform)stats.transform, new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(800f, 320f));

            if (result.Standings != null && result.Standings.Count > 0)
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < result.Standings.Count; i++) sb.AppendLine($"{i + 1}.  {result.Standings[i]}");
                var standings = panel.AddText("Standings", sb.ToString(),
                    24, TextAnchor.MiddleCenter, new Color(0.65f, 0.65f, 0.72f));
                Anchor(panel, (RectTransform)standings.transform, new Vector2(0.5f, 0.235f), Vector2.zero, new Vector2(700f, 220f));
            }

            float y = 0.10f;
            var retry = panel.AddButton("Retry", "RETRY", Vector2.zero, new Vector2(300f, 76f), onRetry, null, 28);
            SetAnchor((RectTransform)retry.transform, new Vector2(0.30f, y));
            var next = panel.AddButton("Next", won ? "CONTINUE" : "RETRY", Vector2.zero, new Vector2(300f, 76f),
                won ? (Action)onNext : onRetry, won ? new Color(0.72f, 0.08f, 0.08f) : null, 28);
            SetAnchor((RectTransform)next.transform, new Vector2(0.50f, y));
            var menu = panel.AddButton("Menu", "MAIN MENU", Vector2.zero, new Vector2(300f, 76f), onMainMenu, null, 28);
            SetAnchor((RectTransform)menu.transform, new Vector2(0.70f, y));
            return panel.GameObject;
        }

        private static void Anchor(Panel panel, RectTransform child, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            child.anchorMin = anchor; child.anchorMax = anchor; child.pivot = anchor;
            child.anchoredPosition = offset; child.sizeDelta = size;
        }

        private static void SetAnchor(RectTransform rt, Vector2 anchor)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
