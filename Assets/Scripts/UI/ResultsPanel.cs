using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>End-of-match screen: big placement header, 2x2 stat cards and the way back to the menu.</summary>
    public class ResultsPanel : UIPanel
    {
        private const string MatchesKey = "pubg.matches";
        private const string KillsKey = "pubg.kills";
        private const string BestKey = "pubg.best";
        private const int NoBest = 99;
        private const string HashTag = "<color=#F29E26>#</color>";

        private readonly GameUI _ui;
        private Text _placementText;
        private Text _subText;
        private Text _killValue;
        private Text _timeValue;
        private Text _aliveValue;
        private Text _totalValue;
        private bool _saved;

        public ResultsPanel(GameUI ui)
        {
            _ui = ui;
        }

        public override void Build(RectTransform parent)
        {
            Root = UIBuild.Node("ResultsPanel", parent);
            UIBuild.Stretch(Root);

            UIBuild.Backdrop(Root, true);
            UIBuild.PanelHeader(Root, "SONUÇ");
            BuildHeader();
            BuildStatsGrid();
            BuildMenuButton();
            UIBuild.Footer(Root);
        }

        private void BuildHeader()
        {
            Vector2 top = new Vector2(0.5f, 1f);

            _placementText = UIBuild.Label("Placement", Root, HashTag + "1 / 20", 96, UIBuild.White,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _placementText.supportRichText = true;
            _placementText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_placementText.rectTransform, top, top, new Vector2(0f, -84f), new Vector2(700f, 132f));

            _subText = UIBuild.Label("Sub", Root, "MAÇ BİTTİ", 34, UIBuild.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _subText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_subText.rectTransform, top, top, new Vector2(0f, -222f), new Vector2(700f, 52f));
        }

        private void BuildStatsGrid()
        {
            RectTransform grid = UIBuild.Node("StatsGrid", Root);
            UIBuild.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -36f), new Vector2(560f, 272f));
            Vector2 tl = new Vector2(0f, 1f);

            _killValue = MakeStatCard(grid, "CardKill", "KILL", tl, new Vector2(0f, 0f), new Vector2(272f, 128f));
            _timeValue = MakeStatCard(grid, "CardTime", "SÜRE", tl, new Vector2(288f, 0f), new Vector2(272f, 128f));
            _aliveValue = MakeStatCard(grid, "CardAlive", "KALAN", tl, new Vector2(0f, -144f), new Vector2(272f, 128f));
            _totalValue = MakeStatCard(grid, "CardTotal", "TOPLAM", tl, new Vector2(288f, -144f), new Vector2(272f, 128f));
        }

        private static Text MakeStatCard(Transform parent, string name, string caption, Vector2 anchor,
            Vector2 pos, Vector2 size)
        {
            Image card = UIBuild.Card(name, parent, anchor, anchor, pos, size, UIBuild.CardBg);
            Transform ct = card.transform;
            Vector2 tl = new Vector2(0f, 1f);

            Text cap = UIBuild.Label("Caption", ct, caption, 12, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            cap.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(cap.rectTransform, tl, tl, new Vector2(18f, -16f), new Vector2(236f, 16f));

            Text value = UIBuild.Label("Value", ct, "0", 32, UIBuild.White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(value.rectTransform, tl, tl, new Vector2(18f, -48f), new Vector2(236f, 56f));
            return value;
        }

        private void BuildMenuButton()
        {
            Button menuBtn = UIBuild.Btn(Root, "MenuBtn", "MENUYE DON", UIBuild.Accent, UIBuild.Ink, 30,
                OnMenuClicked, out _);
            UIBuild.Place(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 60f), new Vector2(420f, 76f));
        }

        public override void OnShow()
        {
            Refresh();
            SaveMatchStats();
        }

        public override void OnHide()
        {
            _saved = false;
        }

        public override void Dispose()
        {
            OnHide();
        }

        /// <summary>Writes the match totals once per showing so a re-render never double counts.</summary>
        private void SaveMatchStats()
        {
            if (_saved) return;
            MatchDirector d = MatchDirector.Instance;
            if (d == null || !d.IsSpawned) return;
            // A match abandoned before it ends (back to menu, host shut down) is not a played game.
            if (!d.MatchOver.Value) { _saved = true; return; }

            PlayerNet lp = d.LocalPlayer;
            bool alive = lp != null && lp.IsAlive;
            int aliveCount = d.AliveCount.Value;
            int placement = alive ? 1 : Mathf.Max(1, aliveCount + 1);
            int kills = lp != null ? lp.Kills.Value : 0;

            int matches = PlayerPrefs.GetInt(MatchesKey, 0) + 1;
            int totalKills = PlayerPrefs.GetInt(KillsKey, 0) + kills;
            int best = Mathf.Min(PlayerPrefs.GetInt(BestKey, NoBest), placement);

            PlayerPrefs.SetInt(MatchesKey, matches);
            PlayerPrefs.SetInt(KillsKey, totalKills);
            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.Save();
            _saved = true;
        }

        private void Refresh()
        {
            MatchDirector d = MatchDirector.Instance;
            if (d == null || !d.IsSpawned)
            {
                if (_placementText != null) _placementText.text = HashTag + "- / " + GameInfo.MaxPlayers;
                if (_subText != null) _subText.text = "MAÇ BİTTİ";
                SetValues("0", "00:00", "0", "0");
                return;
            }

            PlayerNet lp = d.LocalPlayer;
            bool alive = lp != null && lp.IsAlive;
            int aliveCount = d.AliveCount.Value;
            int registered = 0;
            if (d.Players != null)
            {
                for (int i = 0; i < d.Players.Count; i++)
                {
                    PlayerNet p = d.Players[i];
                    if (p != null) registered++;
                }
            }

            int total = registered > 0 ? registered : GameInfo.MaxPlayers;
            int kills = lp != null ? lp.Kills.Value : 0;
            float seconds = d.MatchSeconds.Value;
            int placement = alive ? 1 : Mathf.Max(1, aliveCount + 1);

            if (_placementText != null)
            {
                _placementText.text = HashTag + placement + " / " + total;
            }
            if (_subText != null)
            {
                _subText.text = alive ? "KAZANDIN" : "MAÇ BİTTİ";
            }
            SetValues(kills.ToString(), FormatTime(seconds), aliveCount.ToString(), total.ToString());
        }

        private void SetValues(string kills, string time, string alive, string total)
        {
            if (_killValue != null) _killValue.text = kills;
            if (_timeValue != null) _timeValue.text = time;
            if (_aliveValue != null) _aliveValue.text = alive;
            if (_totalValue != null) _totalValue.text = total;
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int m = total / 60;
            int s = total % 60;
            return (m < 10 ? "0" : "") + m + ":" + (s < 10 ? "0" : "") + s;
        }

        private void OnMenuClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb != null) nb.Leave();
            else if (MatchDirector.Instance != null && MatchDirector.Instance.NetworkManager != null)
                MatchDirector.Instance.NetworkManager.Shutdown();
            _ui.Show(GameUI.Screen.Menu);
        }
    }
}
