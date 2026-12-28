using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// The head of an arrow in brush strokes, for a bow that is drawn against him: over the bow, or at the edge of the picture on the side where the bow is.
    /// White, yellow, red as the string is drawn; it always points to the bow.
    /// </summary>
    public sealed class ArrowMark
    {
        private const float Over = 1.22f, Wide = .43f, High = .37f;
        private static readonly Color White = new Color(.98f, .97f, .93f), Yellow = new Color(1f, .76f, .16f), Red = new Color(.93f, .13f, .07f);

        private readonly Image _picture;
        private Bow _bow;
        private Threat _threat, _last;
        private Color _colour;
        private Vector2 _over;
        private float _seen, _aside, _pops;

        public ArrowMark(Transform hud, Sprite head)
        {
            _picture = Hud.Picture(hud, head, new Vector2(50f, 50f));
            _picture.rectTransform.anchorMin = _picture.rectTransform.anchorMax = Vector2.zero;
            _picture.enabled = false;
        }

        /// <summary>For this bow; null when it is free for another.</summary>
        public Bow Bow => _seen > 0f ? _bow : null;
        public Threat Shows => _picture.enabled ? _threat : Threat.None;
        public bool AtTheEdge => _picture.enabled && _aside > .5f;

        public void TakeUp(Bow bow) => (_bow, _threat, _last, _pops, _seen, _aside, _colour) = (bow, Threat.None, Threat.None, 0f, .001f, -1f, White);

        public void Tick(float dt, Camera view, bool hidden)
        {
            _picture.enabled = false;
            if (_bow == null) _seen = 0f;
            if (_seen <= 0f) return;
            Threat now = hidden ? Threat.None : _bow.Threat;
            if (now > _threat || now != Threat.None && _last == Threat.None) (_threat, _pops) = (now, 1f); // drawn further, or once more
            _last = now;
            _seen = now != Threat.None ? Mathf.MoveTowards(_seen, 1f, dt * 7f) : Mathf.MoveTowards(_seen, 0f, dt * (hidden ? 9f : 3f));
            _pops = Mathf.MoveTowards(_pops, 0f, dt * 4.5f);
            _colour = Color.Lerp(_colour, _threat == Threat.Full ? Red : _threat == Threat.Half ? Yellow : White, 1f - Mathf.Exp(-16f * dt));

            Vector3 at = _bow.Place + Vector3.up * Over, seen = view.WorldToViewportPoint(at);
            bool inside = seen.z > 0f && seen.x > .04f && seen.x < .96f && seen.y > .05f && seen.y < 1.15f;
            Vector2 all = new Vector2(view.pixelWidth, view.pixelHeight);
            if (inside) _over = new Vector2(seen.x, Mathf.Min(seen.y, .93f));
            _aside = _aside < 0f ? inside ? 0f : 1f : Mathf.MoveTowards(_aside, inside ? 0f : 1f, dt * 6f);
            Vector3 to = Vector3.ProjectOnPlane(at - view.transform.position, Vector3.up), ahead = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
            (float x, float y) = ArrowWarning.Edge(Vector3.SignedAngle(ahead, to, Vector3.up));
            float moves = Mathf.SmoothStep(0f, 1f, _aside);
            Vector2 place = Vector2.Lerp(_over, new Vector2(.5f + Wide * x, .5f + High * y), moves);

            _picture.enabled = true;
            float size = Mathf.Lerp(1f, 1.45f, moves) * (_threat == Threat.Full ? 1.2f : 1f) * (1f + .45f * _pops * _pops);
            _picture.rectTransform.position = new Vector3(place.x * all.x, place.y * all.y, 0f);
            _picture.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(0f, Mathf.Atan2(y * High, x * Wide) * Mathf.Rad2Deg + 90f, moves)); // the picture points down
            _picture.rectTransform.localScale = Vector3.one * size;
            _picture.color = new Color(_colour.r, _colour.g, _colour.b, Mathf.SmoothStep(0f, 1f, _seen));
        }
    }
}
