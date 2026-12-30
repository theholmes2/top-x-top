using System;
using DG.Tweening;
using R3;
using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Difficulty
{
    /// <summary>장소별 배경과 버튼을 전환하고 표지판과 등장 지점을 제공합니다.</summary>
    public sealed class LocationView : MonoBehaviour
    {
        /// <summary>시작 화면입니다.</summary>
        [SerializeField] private CanvasGroup title;
        /// <summary>시작 화면의 헌터와 성문 접근 연출입니다.</summary>
        [SerializeField] private TitleView titleView;
        /// <summary>타이틀 전체를 누르는 버튼입니다.</summary>
        [SerializeField] private Button start;
        /// <summary>시작 안내 문구만 천천히 깜박이는 그룹입니다.</summary>
        [SerializeField] private CanvasGroup prompt;
        private Tween pulse;
        /// <summary>도시 난이도 선택을 여닫습니다.</summary>
        [SerializeField] private Button city;
        /// <summary>대장간으로 출발합니다.</summary>
        [SerializeField] private Button forge;
        /// <summary>집으로 귀환합니다.</summary>
        [SerializeField] private Button home;
        /// <summary>전투 전용 조작과 경계입니다.</summary>
        [SerializeField] private GameObject[] battle;
        /// <summary>난이도 선택과 확정 버튼입니다.</summary>
        [SerializeField] private GameObject[] selection;
        /// <summary>집 배경과 표지판입니다.</summary>
        [SerializeField] private GameObject house;
        /// <summary>대장간 배경과 임시 NPC입니다.</summary>
        [SerializeField] private GameObject smithy;
        /// <summary>도시 사냥터입니다.</summary>
        [SerializeField] private GameObject forest;
        /// <summary>이동 시 닫을 장비 창입니다.</summary>
        [SerializeField] private GameObject inventory;
        /// <summary>도시 진입 표지판입니다.</summary>
        [SerializeField] private Transform citySign;
        /// <summary>대장간 진입 표지판입니다.</summary>
        [SerializeField] private Transform forgeSign;
        /// <summary>집에서 서 있을 위치입니다.</summary>
        [SerializeField] private Transform homeSpot;
        /// <summary>대장간에서 서 있을 위치입니다.</summary>
        [SerializeField] private Transform forgeSpot;
        private LocationViewModel model;
        private IDisposable subscription;
        private Tween fade;

        internal float SignX(LocationType target)
        {
            return target == LocationType.City ? citySign.position.x : forgeSign.position.x;
        }

        internal Vector3 Spot(LocationType target)
        {
            return target == LocationType.Blacksmith ? forgeSpot.position : homeSpot.position;
        }

        internal void Bind(LocationViewModel next)
        {
            Unbind();
            if (!title || !titleView || !prompt || !start || !city || !forge || !home || !house || !smithy || !forest ||
                !inventory || !citySign || !forgeSign || !homeSpot || !forgeSpot ||
                battle == null || selection == null || battle.Length == 0 || selection.Length == 0 ||
                Array.Exists(battle, item => !item) || Array.Exists(selection, item => !item))
            {
                throw new InvalidOperationException("장소 배경·입력·이동 지점 연결을 확인하세요.");
            }

            model = next;
            start.onClick.AddListener(model.Home);
            city.onClick.AddListener(model.City);
            forge.onClick.AddListener(model.Forge);
            home.onClick.AddListener(model.Home);
            subscription = model.Changed.Subscribe(_ => Render());
            Render();
        }

        internal void FadeTitle(Action completed, Action interrupted)
        {
            fade = titleView.EnterVillage(title, prompt).OnComplete(() =>
            {
                fade = null;
                completed();
            }).OnKill(() =>
            {
                if (fade != null)
                {
                    fade = null;
                    interrupted();
                }
            });
        }

        private void Render()
        {
            bool intro = model.Current == LocationType.Title;
            bool atHome = model.Current == LocationType.Home;
            bool inCity = model.Current == LocationType.City;
            bool ready = !model.Busy;
            title.gameObject.SetActive(intro);
            start.interactable = intro && ready && !model.Loading;
            if (intro && model.Status != null && prompt && prompt.GetComponentInChildren<TMPro.TMP_Text>() is { } label)
            {
                label.text = model.Status;
            }
            if (intro && ready && pulse == null && prompt)
            {
                titleView.Show();
                pulse = prompt.DOFade(.56f, .85f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
            }
            else if (!intro || !ready)
            {
                StopPulse(!intro);
            }
            if (ready)
            {
                fade?.Kill();
                fade = null;
                title.alpha = intro ? 1f : 0f;
            }
            if (!intro) titleView.StopIdle();
            if (!ready || intro)
            {
                inventory.SetActive(false);
            }

            house.SetActive(atHome || intro);
            forest.SetActive(inCity);
            smithy.SetActive(model.Current == LocationType.Blacksmith);
            city.gameObject.SetActive(atHome && ready);
            forge.gameObject.SetActive(atHome && ready);
            home.gameObject.SetActive(!atHome && !intro && ready);
            foreach (var item in battle)
            {
                item.SetActive(inCity && ready);
            }
            foreach (var item in selection)
            {
                item.SetActive(ready && inCity);
            }
        }

        private void StopPulse(bool reset = true)
        {
            pulse?.Kill();
            pulse = null;
            if (reset && prompt)
            {
                prompt.alpha = 1f;
            }
        }

        internal void Unbind()
        {
            StopPulse();
            titleView?.StopIdle();
            fade?.Kill();
            fade = null;
            subscription?.Dispose();
            subscription = null;
            if (model == null)
            {
                return;
            }

            if (start)
            {
                start.onClick.RemoveListener(model.Home);
                city.onClick.RemoveListener(model.City);
                forge.onClick.RemoveListener(model.Forge);
                home.onClick.RemoveListener(model.Home);
            }
            model = null;
        }

        private void OnDestroy() => Unbind();
    }
}
