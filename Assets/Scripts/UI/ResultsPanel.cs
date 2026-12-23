using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>End-of-match screen: placement, survivor/death counts and the way back to the menu.</summary>
    public class ResultsPanel : UIPanel
    {
        private const string MatchesKey = "pubg.matches";
        private const string KillsKey = "pubg.kills";
        private const string BestKey = "pubg.best";
        private const int NoBest = 99;

        private readonly GameUI _ui;
        private Text _subText;
        private Text _statsText;
        private bool _saved;

        public ResultsPanel(GameUI ui)
        {
            _ui = ui;
        }

        public override void Build(RectTransform parent)
        {
            Root = UIBuild.Node("ResultsPanel", parent);
            UIBuild.Stretch(Root);

            Image bg = UIBuild.Img("Bg", Root, UIBuild.ModalBg, true);
            UIBuild.Stretch(bg.rectTransform);

            Image card = UIBuild.Img("Card", Root, UIBuild.PanelBg);
            UIBuild.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(820f, 580f));
            Transform c = card.transform;
            Vector2 cTop = new Vector2(0.5f, 1f);

            Text title = UIBuild.Label("Title", c, "MAC BITTI", 72, UIBuild.White, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Place(title.rectTransform, cTop, cTop, new Vector2(0f, -40f), new Vector2(760f, 90f));

            Image underline = UIBuild.Img("Underline", c, UIBuild.Accent);
            UIBuild.Place(underline.rectTransform, cTop, cTop, new Vector2(0f, -136f), new Vector2(320f, 6f));

            _subText = UIBuild.Label("Sub", c, "", 40, UIBuild.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Place(_subText.rectTransform, cTop, cTop, new Vector2(0f, -170f), new Vector2(760f, 56f));

            _statsText = UIBuild.Label("Stats", c, "", 28, UIBuild.White, TextAnchor.UpperCenter);
            UIBuild.Place(_statsText.rectTransform, cTop, cTop, new Vector2(0f, -250f), new Vector2(720f, 180f));

            Button menuBtn = UIBuild.Btn(c, "MenuBtn", "MENUYE DON", UIBuild.Accent, UIBuild.Ink, 32, OnMenuClicked, out _);
            UIBuild.Place(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 46f), new Vector2(380f, 80f));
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

        /// <summary>Writes the match totals once per showing so a re-render never double counts.</summary>
        private void SaveMatchStats()
        {
            if (_saved) return;
            MatchDirector d = MatchDirector.Instance;
            if (d == null || !d.IsSpawned) return;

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
                _subText.text = "MAC BITTI";
                _statsText.text = "";
                return;
            }

            PlayerNet lp = d.LocalPlayer;
            bool alive = lp != null && lp.IsAlive;
            int aliveCount = d.AliveCount.Value;
            int registered = 0;
            int dead = 0;
            if (d.Players != null)
            {
                for (int i = 0; i < d.Players.Count; i++)
                {
                    PlayerNet p = d.Players[i];
                    if (p == null) continue;
                    registered++;
                    if (!p.IsAlive) dead++;
                }
            }

            int total = registered;
            int kills = lp != null ? lp.Kills.Value : 0;
            float seconds = d.MatchSeconds.Value;
            int placement = alive ? 1 : Mathf.Max(1, aliveCount + 1);
            _subText.text = alive ? "ZAFER!   #1" : "ELENDIN   #" + placement;

            string stats = "Kill: " + kills + "    Siralama: #" + placement +
                           "\nHayatta kalma: " + FormatTime(seconds) +
                           "\nKalan oyuncu: " + aliveCount + "    Olen oyuncu: " + dead +
                           "\nToplam oyuncu: " + total;
            _statsText.text = stats;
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
