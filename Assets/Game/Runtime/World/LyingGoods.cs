using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Lets Ren pick up every <see cref="LyingGood"/>.</summary>
    public sealed class LyingGoods : MonoBehaviour
    {
        private const float Near = 1.5f, Level = .9f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;

        private Combatant _self;
        private Transform _hand;
        private LyingGood _near;

        private static (string Offer, Find Found) Of(Goods what) => what switch
        {
            Goods.OldKnife => ("Take the old knife", Find.OldKnife),
            _ => ("Take it", Find.HunterKnife)
        };

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _hand = player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            talk.AsideTaken += Takes;
        }

        private void Update()
        {
            if (GameTime.Paused || !player.isActiveAndEnabled) return;
            _near = null;
            bool free = !talk.Busy && !player.PicksUp && !player.Works && !player.Labours && !player.Rides && !player.Sits && _self.Target == null && !_self.Fighter.IsDead;
            for (int i = LyingGood.All.Count - 1; i >= 0; i--)
            {
                LyingGood one = LyingGood.All[i];
                if (player.Pack.HasEmptied(one.Place)) { if (!player.PicksUp) one.gameObject.SetActive(false); continue; }
                Vector3 to = one.transform.position - player.transform.position;
                if (free && Mathf.Abs(to.y) < Level && new Vector2(to.x, to.z).magnitude < Near) _near = one;
            }
            talk.OfferAside(this, _near != null ? "E  " + Of(_near.What).Offer : "");
        }

        private void Takes()
        {
            if (!talk.IsAsideOf(this) || _near == null) return;
            LyingGood one = _near;
            player.PickUp(one.transform.position, () => Savings.InHand(one.transform, _hand, player.transform), () =>
            {
                if (player.Pack.Empties(one.Place, 0)) { player.Pack.Takes(one.What); hud.Found(Of(one.What).Found); }
                one.gameObject.SetActive(false);
            });
        }
    }
}
