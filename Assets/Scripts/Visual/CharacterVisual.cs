using UnityEngine;

namespace PubgClone
{
    /// <summary>Builds the placeholder body at spawn and hides it while the owner is in first person.</summary>
    public class CharacterVisual : MonoBehaviour
    {
        public bool IsBot;
        public Color BodyColor = new Color(0.35f, 0.45f, 0.30f, 1f);

        private GameObject _body;
        private bool _visible = true;

        private void Awake()
        {
            if (_body == null)
            {
                _body = PlaceholderArt.BuildCharacterVisual(transform, BodyColor, IsBot);
            }
        }

        private void Update()
        {
            var net = GetComponentInParent<PlayerNet>();
            if (net != null && net.IsSpawned)
            {
                if (net.Deploy.Value == PlayerFlight.ModePlane) SetVisible(false);
                else if (!_visible) SetVisible(true);
            }
        }

        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            if (_body != null) _body.SetActive(visible);
        }

        public void Rebuild()
        {
            if (_body != null) Destroy(_body);
            _body = PlaceholderArt.BuildCharacterVisual(transform, BodyColor, IsBot);
            _body.SetActive(_visible);
        }
    }
}
