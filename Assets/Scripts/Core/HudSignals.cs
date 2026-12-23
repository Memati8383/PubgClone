using System;

namespace PubgClone
{
    /// <summary>Tiny event hub so the HUD never holds a hard reference to gameplay.</summary>
    public static class HudSignals
    {
        public static Action<string> PromptChanged;
        public static Action<string> Toast;
        public static Action<int, string> KillFeed;

        private static string _prompt;

        public static string Prompt => _prompt;

        public static void SetPrompt(string text)
        {
            if (_prompt == text) return;
            _prompt = text;
            PromptChanged?.Invoke(text);
        }

        public static void Say(string text) => Toast?.Invoke(text);

        public static void Feed(int killerId, string text) => KillFeed?.Invoke(killerId, text);
    }
}
