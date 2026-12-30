using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Player
{
    /// <summary>검 전달부터 망치 접촉과 결과 표시까지 위탁 화면 한 번의 수명을 관리합니다.</summary>
    public sealed class ForgeWorkGlue : MonoBehaviour
    {
        /// <summary>현재 검과 단계입니다.</summary>
        [SerializeField] TMP_Text title;
        /// <summary>시도 비용과 지갑 잔액입니다.</summary>
        [SerializeField] TMP_Text cost;
        /// <summary>입력 안내와 마지막 판정입니다.</summary>
        [SerializeField] TMP_Text feedback;
        /// <summary>검 종류별 한 줄씩 그린 원화입니다.</summary>
        [SerializeField] RawImage blade;
        /// <summary>모루에 닿는 검의 그림자입니다.</summary>
        [SerializeField] RawImage shadow;
        /// <summary>망치 머리 하단을 기준으로 회전합니다.</summary>
        [SerializeField] RawImage hammer;
        /// <summary>접촉 순간 재사용하는 불티입니다.</summary>
        [SerializeField] Image[] sparks;
        /// <summary>검을 누른 뒤 접촉하기까지 걸리는 초입니다.</summary>
        [SerializeField, Min(.05f)] float strikeSeconds = .16f;

        WeaponInventoryViewModel vm;
        TMP_Text odds;
        Button target;
        Sequence motion;
        Sequence burst;
        AudioSource ring;
        Vector2 rest;
        Vector2 contact;
        float lastHit = -10;
        int heat;

        internal void Validate()
        {
            if (!title || !cost || !feedback || !blade || !shadow || !hammer ||
                !blade.texture || !hammer.texture || !shadow.texture || !GetComponent<AudioSource>() ||
                !GetComponent<CanvasGroup>() || sparks == null || sparks.Length == 0 ||
                System.Array.Exists(sparks, spark => !spark))
            {
                throw new System.InvalidOperationException("SmithWork의 강화 연출 참조를 확인하세요.");
            }
        }

        internal void Bind(WeaponInventoryViewModel model, PanelGlue panel)
        {
            vm = model;
            odds = panel.body;
            target = panel.Connect(PanelAction.Upgrade, Strike);
            rest = hammer.rectTransform.anchoredPosition;
            contact = blade.rectTransform.anchoredPosition;
            Rect row = new Rect(0, (3 - (int)vm.Held.Value.Id) * .25f, 1, .25f);
            blade.uvRect = shadow.uvRect = row;
            ring = GetComponent<AudioSource>();
            ring.clip = MakeRing();
            feedback.text = "검을 눌러 강화";
            Present();
        }

        void Present()
        {
            var group = GetComponent<CanvasGroup>();
            group.alpha = 0;
            var hand = Instantiate(blade, transform.parent, false);
            hand.rectTransform.anchoredPosition = new Vector2(-150, 60);
            hand.rectTransform.localScale = Vector3.one * .12f;
            motion = DOTween.Sequence();
            motion.Append(hand.rectTransform.DOAnchorPos(new Vector2(-14, 153), .48f));
            motion.Join(hand.rectTransform.DOLocalRotate(new Vector3(0, 0, -6), .48f));
            motion.AppendInterval(.22f);
            motion.Append(group.DOFade(1, .28f));
            motion.Join(hand.DOFade(0, .18f));
            blade.rectTransform.anchoredPosition = contact + Vector2.up * 80;
            motion.Join(blade.rectTransform.DOAnchorPosY(contact.y, .28f));
            motion.OnComplete(() =>
            {
                Destroy(hand.gameObject);
                Ready();
            });
        }

        void Ready()
        {
            motion = null;
            Render();
        }

        internal void Render()
        {
            if (vm?.Held is not WeaponKey key)
            {
                return;
            }
            target.interactable = motion == null && vm.CanUpgrade;
            title.text = vm.Name(key);
            long attack = vm.Attack(key, key.Rank);
            if (key.Rank == WeaponInventoryBrick.MaxRank)
            {
                odds.text = "최대 강화";
                cost.text = $"공격력 {attack}     보유 {vm.Balance:N0} G";
                return;
            }
            var rates = vm.Odds(key.Rank);
            odds.text = $"+{key.Rank + 1} 도전     <color=#84F4BD>성공 {rates.up}%</color>     유지 {rates.stay}%     <color=#FF856E>하락 {rates.drop}%</color>";
            string price = vm.CanUpgrade ? $"{vm.Cost(key):N0} G" : $"<color=#FF856E>{vm.Cost(key):N0} G (잔액 부족)</color>";
            cost.text = $"공격력 {attack} → {vm.Attack(key, key.Rank + 1)}      비용 {price}      보유 {vm.Balance:N0} G";
        }

        void Strike()
        {
            if (motion != null || vm == null || !vm.CanUpgrade)
            {
                return;
            }
            var key = vm.Held.Value;
            target.interactable = false;
            hammer.enabled = true;
            var tool = hammer.rectTransform;
            motion = DOTween.Sequence();
            motion.Append(tool.DOAnchorPos(contact, strikeSeconds).SetEase(Ease.InQuad));
            motion.Join(tool.DOLocalRotate(Vector3.zero, strikeSeconds).SetEase(Ease.InQuad));
            motion.AppendCallback(() => Contact(key));
            motion.Append(tool.DOAnchorPos(rest, .21f).SetEase(Ease.OutQuad));
            motion.Join(tool.DOLocalRotate(Vector3.back * 32, .21f));
            motion.OnComplete(() =>
            {
                hammer.enabled = false;
                Ready();
            });
        }

        void Contact(WeaponKey before)
        {
            if (vm == null || !vm.Held.Equals(before) || !vm.CanUpgrade)
            {
                return;
            }
            vm.Upgrade();
            if (vm?.Held is not WeaponKey after)
            {
                return;
            }
            bool up = after.Rank > before.Rank;
            bool milestone = up && (after.Rank == 5 || after.Rank == 10);
            heat = Time.unscaledTime - lastHit < 1.1f ? Mathf.Min(heat + 1, 5) : 0;
            lastHit = Time.unscaledTime;
            feedback.text = up ? $"강화 성공   +{after.Rank}" :
                after.Rank == before.Rank ? $"단계 유지   +{after.Rank}" : $"단계 하락   +{after.Rank}";
            feedback.color = up ? new Color(1, .81f, .38f) : after.Rank == before.Rank ? Color.white : new Color(1, .4f, .28f);
            ring.pitch = up ? 1 + heat * .04f : .78f;
            ring.Play();
            Impact(milestone);
        }

        void Impact(bool milestone)
        {
            burst?.Kill();
            burst = DOTween.Sequence();
            blade.rectTransform.anchoredPosition = contact;
            blade.color = new Color(1, .74f - heat * .08f, .32f);
            burst.Append(blade.DOColor(Color.white, .8f));
            burst.Join(blade.rectTransform.DOPunchAnchorPos(Vector2.down * (milestone ? 16 : 8), .2f, 6));
            feedback.transform.localScale = Vector3.one * (milestone ? 1.6f : 1.22f);
            burst.Join(feedback.transform.DOScale(1, .28f));
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = sparks[i];
                float angle = i * 137.5f;
                float distance = (62 + i * 39 % 130) * (milestone ? 1.65f : 1 + heat * .07f);
                var rotation = Quaternion.Euler(0, 0, angle);
                spark.rectTransform.localRotation = rotation;
                spark.rectTransform.anchoredPosition = contact;
                spark.color = i % 3 == 0 ? Color.white : new Color(1, .53f, .09f);
                burst.Insert(0, spark.rectTransform.DOAnchorPos(contact + (Vector2)(rotation * Vector3.right) * distance, .36f));
                burst.Insert(.04f, spark.DOFade(0, .28f));
            }
        }

        // 금속 충격의 짧은 비조화 공명을 화면당 한 번 합성합니다.
        static AudioClip MakeRing()
        {
            const int rate = 24000;
            var samples = new float[12000];
            var noise = new System.Random(42);
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / rate;
                float wave = time * 2 * Mathf.PI;
                samples[i] = .16f * Mathf.Exp(-10 * time) * (Mathf.Sin(1412 * wave) +
                    .45f * Mathf.Sin(3174 * wave) + .34f * Mathf.Sin(4761 * wave)) +
                    Mathf.Exp(-80 * time) * ((float)noise.NextDouble() - .5f);
            }
            var clip = AudioClip.Create("Forge impact", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        internal void Release()
        {
            motion?.Kill();
            burst?.Kill();
            if (target)
            {
                target.onClick.RemoveListener(Strike);
            }
            if (ring && ring.clip)
            {
                ring.Stop();
                Destroy(ring.clip);
                ring.clip = null;
            }
            vm = null;
        }

        void OnDestroy() => Release();
    }
}
