using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// How much life and breath Ren has, below at the left: life is the blade of a sword, breath the thread under it.
    /// The blade is made of pieces that nobody sees while it is whole. A wound bursts them off, from the point to the guard; what has not fallen looks as it always did.
    /// When life comes back they rise again from below, one after the other, and join.
    /// The more the sword has him, the more it looks like it.
    /// </summary>
    public sealed class LifeSword
    {
        /// <summary>Pixels of the picture to those of the screen; how fast the curse creeps on when it is seen.</summary>
        private const float Scale = 576f / 1024f, High = 108f, Creeps = .06f;
        /// <summary>How the pieces fall, and within what time all of a wound are off.</summary>
        private const float Falls = 1150f, After = .09f, Gone = -110f;
        /// <summary>How long a piece takes to rise to its place, and how long after the one before it at the least.</summary>
        private const float Rises = .55f, Apart = .06f;
        private static readonly int Held = Shader.PropertyToID("_Held"), Breath = Shader.PropertyToID("_Breath"),
            Corruption = Shader.PropertyToID("_Corruption"), Beat = Shader.PropertyToID("_Beat"), Seen = Shader.PropertyToID("_Seen");

        /// <summary>One piece by itself: only while it falls or comes back.</summary>
        private struct Piece
        {
            public RawImage Picture;
            public RectTransform Place;
            public Vector2 Home, Off, Speed, From;
            /// <summary>Turned in the picture, and over itself: so it flashes.</summary>
            public float Turn, Spin, Over, Tumbles, Waits, Risen;
            public bool Falling, Rising;
            public byte Light;
        }

        private readonly RawImage _picture;
        private readonly Material _look;
        private readonly RectTransform _place;
        private readonly Piece[] _pieces;
        private readonly Shards _shards;
        private float _seen, _life = 1f, _shakes, _corruption = -1f;
        private int _held;
        private float _queue;

        /// <param name="shards">Where each piece lies in the picture: x, y, width, height, and how much life is left when it falls, in thousandths; a line for each.</param>
        public LifeSword(Transform hud, Material look, TextAsset shards)
        {
            _look = new Material(look);
            _picture = Picture(hud, "Life");
            _place = _picture.rectTransform;
            _place.pivot = Vector2.zero;
            _place.sizeDelta = new Vector2(1024f * Scale, High);
            string[] lines = shards.text.Trim().Split('\n');
            _pieces = new Piece[lines.Length];
            var left = new float[lines.Length];
            for (int i = 0; i < _pieces.Length; i++)
            {
                string[] n = lines[i].Split(' ');
                float x = int.Parse(n[0]), y = int.Parse(n[1]), wide = int.Parse(n[2]), high = int.Parse(n[3]), all = High / Scale;
                left[i] = int.Parse(n[4]) / 1000f;
                RawImage picture = Picture(_place, "Shard");
                picture.uvRect = new Rect(x / 1024f, 1f - (y + high) / all, wide / 1024f, high / all);
                picture.rectTransform.pivot = new Vector2(.5f, .5f);
                picture.rectTransform.sizeDelta = new Vector2(wide, high) * Scale;
                picture.enabled = false;
                _pieces[i] = new Piece { Picture = picture, Place = picture.rectTransform, Home = new Vector2(x + wide * .5f, all - y - high * .5f) * Scale };
            }
            _shards = new Shards(left);
            _held = _shards.Count;
        }

        private RawImage Picture(Transform on, string name)
        {
            var picture = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
            picture.transform.SetParent(on, false);
            (picture.raycastTarget, picture.texture, picture.material) = (false, _look.mainTexture, _look);
            picture.rectTransform.anchorMin = picture.rectTransform.anchorMax = Vector2.zero;
            return picture;
        }

        /// <param name="corruption">How far the sword has him, 0..1.</param>
        public void Tick(float dt, Fighter who, float corruption, bool hidden)
        {
            _seen = Mathf.MoveTowards(_seen, hidden ? 0f : 1f, dt * 2.5f);
            float life = who.Health.Fraction;
            if (life < _life - .001f) _shakes = Mathf.Max(_shakes, Mathf.Clamp01(.35f + (_life - life) * 2f));
            _life = life > _life ? Mathf.MoveTowards(_life, life, dt * .8f) : life;
            _shakes = Mathf.MoveTowards(_shakes, 0f, dt * 2.2f);
            if (_corruption < 0f) _corruption = corruption; // so it was when the game was opened
            if (_seen >= 1f || corruption < _corruption) _corruption = Mathf.MoveTowards(_corruption, corruption, dt * Creeps);
            _picture.enabled = _seen > 0f;
            float now = Time.unscaledTime;
            Break(dt);
            if (!_picture.enabled) return;
            _look.SetFloat(Breath, who.Stamina.Fraction);
            _look.SetFloat(Corruption, _corruption);
            _look.SetFloat(Beat, Mathf.Pow(Mathf.Max(0f, Mathf.Sin(now * 2.1f)), 6f));
            _look.SetFloat(Seen, _seen);
            _place.anchoredPosition = new Vector2(34f + 9f * _shakes * Mathf.Sin(now * 71f), 26f + 5f * _shakes * Mathf.Sin(now * 53f));
        }

        private void Break(float dt)
        {
            int held = _shards.Held(_life);
            bool seen = _picture.enabled;
            for (int i = held; i < _held && seen; i++) Burst(ref _pieces[i]);
            _queue = Mathf.Max(0f, _queue - dt);
            for (int i = _held; i < held && seen; i++) { Return(ref _pieces[i], _queue); _queue += Apart; }
            _held = held;
            int joined = held;
            for (int i = 0; i < _pieces.Length; i++)
            {
                ref Piece piece = ref _pieces[i];
                if (!seen) piece.Falling = piece.Rising = false; // nobody watches: it is where it belongs
                bool moves = (piece.Falling || piece.Rising) && (piece.Waits -= dt) <= 0f;
                if (piece.Falling && moves) Fall(ref piece, dt);
                else if (piece.Rising && moves) Rise(ref piece, dt);
                if (piece.Rising) joined = Mathf.Min(joined, i);
                bool shown = piece.Falling || piece.Rising;
                if (piece.Picture.enabled != shown) piece.Picture.enabled = shown;
                if (shown) Put(ref piece, i);
            }
            _look.SetFloat(Held, joined);
        }

        private static void Fall(ref Piece piece, float dt)
        {
            piece.Speed.y -= Falls * dt;
            piece.Off += piece.Speed * dt;
            piece.Turn += piece.Spin * dt;
            piece.Over += piece.Tumbles * dt;
            piece.Falling = piece.Home.y + piece.Off.y > Gone;
        }

        /// <summary>Fast from below, slower the nearer it comes, and the turning runs out in its place.</summary>
        private static void Rise(ref Piece piece, float dt)
        {
            piece.Risen = Mathf.Min(1f, piece.Risen + dt / Rises);
            float left = 1f - piece.Risen, far = left * left * left;
            piece.Off = piece.From * far;
            piece.Turn = piece.Spin * far;
            piece.Over = piece.Tumbles * far;
            piece.Rising = piece.Risen < 1f;
        }

        private static void Put(ref Piece piece, int index)
        {
            piece.Place.anchoredPosition = piece.Home + piece.Off;
            piece.Place.localRotation = Quaternion.Euler(0f, 0f, piece.Turn) * Quaternion.Euler(piece.Over, 0f, 0f);
            // Steel that turns catches the light: 128 is as it lies on the blade.
            byte light = (byte)Mathf.RoundToInt(128f + 118f * Mathf.Sin(piece.Over * 2f * Mathf.Deg2Rad));
            if (light == piece.Light) return;
            piece.Light = light;
            piece.Picture.color = new Color32(255, 255, light, (byte)((index + 1) * 6)); // alpha tells the shader which one it is
        }

        /// <summary>It flies off, a splinter wilder than a heavy piece, and falls out of the picture. One that was just coming back falls from where it is.</summary>
        private static void Burst(ref Piece piece)
        {
            float light = Mathf.InverseLerp(60f, 12f, piece.Place.sizeDelta.x);
            if (!piece.Rising) (piece.Off, piece.Turn, piece.Over) = (Vector2.zero, 0f, 0f);
            piece.Speed = new Vector2(Random.Range(-90f, 190f), Random.Range(60f, 230f)) * Mathf.Lerp(1f, 2f, light);
            piece.Spin = Random.Range(-260f, 260f) * Mathf.Lerp(1f, 2.4f, light);
            piece.Tumbles = Random.Range(200f, 520f) * (Random.value < .5f ? -1f : 1f);
            (piece.Waits, piece.Falling, piece.Rising) = (Random.Range(0f, After), true, false);
        }

        private static void Return(ref Piece piece, float waits)
        {
            piece.From = new Vector2(Random.Range(-70f, 70f), Gone - piece.Home.y);
            (piece.Spin, piece.Tumbles) = (Random.Range(-200f, 200f), Random.Range(-300f, 300f));
            (piece.Off, piece.Turn, piece.Over, piece.Risen) = (piece.From, piece.Spin, piece.Tumbles, 0f);
            (piece.Waits, piece.Falling, piece.Rising) = (waits, false, true);
        }
    }
}
