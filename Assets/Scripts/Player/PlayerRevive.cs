using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Local-player revive interaction: stands within 2.5 m of a downed team-mate and presses F.
    /// The server call itself lives on PlayerNet (ReviveServerRpc), so this component only
    /// picks the target and drives the prompt.
    /// </summary>
    [DefaultExecutionOrder(-80)]   // revive outranks vehicle and crate on the same Interact press
    public class PlayerRevive : MonoBehaviour
    {
        public const float Range = 2.5f;
        private const string PromptPrefix = "F: Dirilt ";

        private PlayerNet _net;
        private PlayerNet _target;

        private void Awake()
        {
            _net = GetComponent<PlayerNet>();
        }

        private void Update()
        {
            _target = ResolveTarget();
            if (_target == null) return;

            if (InputHub.ConsumeInteract())
            {
                _target.ReviveServerRpc();
                GameAudio.Ensure();
                if (GameAudio.Instance != null) GameAudio.Instance.PlayPickup(_target.transform.position);
                _target = null;
            }
        }

        private void LateUpdate()
        {
            // LateUpdate so the revive prompt outranks the loot prompt PlayerInteractor writes
            // in Update; a crate in reach must not flicker the revive line off every frame.
            if (_target != null)
            {
                HudSignals.SetPrompt(PromptPrefix + DisplayName(_target));
                return;
            }

            string current = HudSignals.Prompt;
            if (current != null && current.StartsWith(PromptPrefix)) HudSignals.SetPrompt(null);
        }

        private void OnDisable()
        {
            _target = null;
            string current = HudSignals.Prompt;
            if (current != null && current.StartsWith(PromptPrefix)) HudSignals.SetPrompt(null);
        }

        private PlayerNet ResolveTarget()
        {
            if (_net == null || !_net.IsOwner || _net.IsBot.Value) return null;
            if (!_net.IsAlive || _net.Down.Value) return null;

            int team = _net.TeamId.Value;
            if (team == 0) return null; // solo: nothing to revive, no prompt

            MatchDirector d = MatchDirector.Instance;
            if (d == null || d.Players == null) return null;

            Vector3 origin = transform.position;
            float rangeSqr = Range * Range;
            PlayerNet best = null;
            float bestSqr = float.MaxValue;

            for (int i = 0; i < d.Players.Count; i++)
            {
                PlayerNet p = d.Players[i];
                if (p == null || p == _net) continue;
                if (!p.IsSpawned || !p.Down.Value) continue;
                if (p.TeamId.Value != team) continue;

                float sqr = (p.transform.position - origin).sqrMagnitude;
                if (sqr > rangeSqr || sqr >= bestSqr) continue;
                bestSqr = sqr;
                best = p;
            }

            return best;
        }

        private static string DisplayName(PlayerNet p)
        {
            string name = p.Nameplate.Value.ToString();
            if (!string.IsNullOrEmpty(name)) return name;
            return p.IsBot.Value ? "Bot" : "Oyuncu";
        }
    }
}
