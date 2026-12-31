using System;
using System.Collections.Generic;
using DG.Tweening;
using R3;
using TMPro;
using TopXTop.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Difficulty
{
    /// <summary>집에서 보유 카드와 상세 정보, 교환 및 뽑기 결과를 표시합니다.</summary>
    public sealed class CompanionView : MonoBehaviour
    {
        /// <summary>집에서 인벤토리 열기입니다.</summary>
        public Button Open;
        /// <summary>인벤토리 전체입니다.</summary>
        public GameObject Panel;
        /// <summary>전투 전용 감광입니다.</summary>
        public Image Dim;
        /// <summary>집으로 돌아가기입니다.</summary>
        public Button Close;
        /// <summary>한 번 뽑기입니다.</summary>
        public Button Draw;
        /// <summary>열 번 뽑기입니다.</summary>
        public Button Ten;
        /// <summary>지갑과 재료입니다.</summary>
        public TMP_Text Wallet;
        /// <summary>천장과 보장입니다.</summary>
        public TMP_Text Pity;
        /// <summary>등급 확률입니다.</summary>
        public TMP_Text Rates;
        /// <summary>빈 목록 안내입니다.</summary>
        public TMP_Text Empty;
        /// <summary>최초 획득 카드 원본입니다.</summary>
        public Button Template;
        /// <summary>보유 목록입니다.</summary>
        public ScrollRect Scroll;
        /// <summary>획득순·등급순·성급순입니다.</summary>
        public Button[] Orders;
        /// <summary>선택한 조력자 정보입니다.</summary>
        public GameObject Detail;
        /// <summary>등급과 이름입니다.</summary>
        public TMP_Text Title;
        /// <summary>선택한 조력자 초상입니다.</summary>
        public RawImage Portrait;
        /// <summary>성급과 각성 가능 여부입니다.</summary>
        public TMP_Text Stars;
        /// <summary>지원 기술과 패시브입니다.</summary>
        public TMP_Text Stats;
        /// <summary>전용 조각 수입니다.</summary>
        public TMP_Text Pieces;
        /// <summary>전용 조각 각성입니다.</summary>
        public Button Awaken;
        /// <summary>재료 각성입니다.</summary>
        public Button Material;
        /// <summary>교환 탭 열기입니다.</summary>
        public Button Shop;
        /// <summary>교환 탭입니다.</summary>
        public GameObject Exchange;
        /// <summary>교환 탭 닫기입니다.</summary>
        public Button Back;
        /// <summary>뽑기권 교환입니다.</summary>
        public Button Ticket;
        /// <summary>각성 재료 교환입니다.</summary>
        public Button Token;
        /// <summary>공용 조각 잔액입니다.</summary>
        public TMP_Text Balance;
        /// <summary>교환 결과입니다.</summary>
        public TMP_Text Notice;
        /// <summary>추첨 결과 화면입니다.</summary>
        public GameObject Results;
        /// <summary>추첨 결과 확인입니다.</summary>
        public Button Confirm;
        /// <summary>개별 획득 연출 카드입니다.</summary>
        public GameObject[] Rewards;
        /// <summary>각성 결과입니다.</summary>
        public TMP_Text Message;

        readonly Dictionary<int, Button> cards = new();
        readonly List<Action> cleanup = new();
        IDisposable watch;
        Sequence reveal;
        static readonly string[] names = { "일반", "희귀", "영웅", "전설" };
        static readonly string[] colors = { "CED8CE", "84CEFF", "D5A5FF", "FFCB64" };

        internal static string GradeLabel(CompanionGrade grade) =>
            $"<color=#{colors[(int)grade]}>{names[(int)grade]}</color>";

        static void Label(Button button, string text) =>
            button.GetComponentInChildren<TMP_Text>(true).text = text;

        /// <summary>본체 시트의 선택 셀에서 발 기준이 같은 42픽셀 정사각형을 모든 초상에 사용합니다.</summary>
        internal static void Face(RawImage image, CompanionConfig member)
        {
            int frame = Mathf.Clamp(member.PortraitFrame, 0, PartyBrick.Frames - 1);
            int x = frame % 10 * 160 + 14;
            int y = (7 - frame / 10) * 100 + 14;
            image.texture = member.Layers[1];
            image.uvRect = new Rect(x / 1600f, y / 800f, 42f / 1600, 42f / 800);
        }

        void Listen(Button button, UnityEngine.Events.UnityAction action)
        {
            button.onClick.AddListener(action);
            cleanup.Add(() => button.onClick.RemoveListener(action));
        }

        internal void Bind(PartyViewModel vm, IReadOnlyDictionary<int, CompanionConfig> definitions)
        {
            Unbind();
            if (!Open || !Panel || !Scroll || !Scroll.content || !Template || !Results ||
                Rewards.Length != 10 || Orders.Length != 3 || !Detail || !Exchange)
            {
                throw new InvalidOperationException("조력자 인벤토리의 목록과 결과 화면을 확인하세요.");
            }
            Listen(Open, () => Panel.SetActive(vm.Available));
            Listen(Close, () => Panel.SetActive(false));
            Listen(Draw, () => vm.Draw(1));
            Listen(Ten, () => vm.Draw(10));
            Listen(Confirm, vm.CloseResults);
            Listen(Awaken, vm.Awaken);
            Listen(Material, vm.UseMaterial);
            Listen(Shop, () =>
            {
                Notice.text = "";
                Exchange.SetActive(true);
            });
            Listen(Back, () => Exchange.SetActive(false));
            Listen(Ticket, () => vm.Exchange(false));
            Listen(Token, () => vm.Exchange(true));
            for (int i = 0; i < Orders.Length; i++)
            {
                var order = (PartyViewModel.Order)i;
                Listen(Orders[i], () =>
                {
                    vm.SortBy(order);
                    Scroll.StopMovement();
                    Scroll.verticalNormalizedPosition = 1;
                });
            }
            Rates.text = $"일반 {vm.Weight(CompanionGrade.Common)}%    희귀 {vm.Weight(CompanionGrade.Rare)}%    " +
                $"영웅 {vm.Weight(CompanionGrade.Hero)}%    전설 {vm.Weight(CompanionGrade.Legendary)}%";
            watch = vm.Changed.Subscribe(_ => Render(vm, definitions));
            Render(vm, definitions);
        }

        void Render(PartyViewModel vm, IReadOnlyDictionary<int, CompanionConfig> definitions)
        {
            Open.gameObject.SetActive(vm.Available);
            if (!vm.Available)
            {
                HidePopups();
                return;
            }
            Wallet.text = $"보석  <color=#8BE5FF>{vm.Gems:N0}</color>     뽑기권  {vm.Tickets}     공용 조각  {vm.Common}     각성 재료  {vm.Materials}";
            Pity.text = $"전설 보장   {vm.Pity} / {vm.LegendaryAt}     ·     10회 뽑기 시 희귀 이상 1명 보장";
            Draw.interactable = vm.CanDraw(1);
            Ten.interactable = vm.CanDraw(10);
            Label(Draw, $"1회 뽑기\n{vm.Payment(1)}");
            Label(Ten, $"10회 뽑기\n{vm.Payment(10)}");
            Balance.text = Wallet.text;
            Label(Ticket, $"뽑기권 1장\n공용 조각 {vm.TicketCost}");
            Label(Token, $"각성 재료 1개\n공용 조각 {vm.MaterialCost}");
            Ticket.interactable = vm.Common >= vm.TicketCost;
            Token.interactable = vm.Common >= vm.MaterialCost;
            Notice.text = vm.Result;
            Message.text = vm.Result;
            Empty.gameObject.SetActive(vm.Owned.Count == 0);
            for (int i = 0; i < Orders.Length; i++)
            {
                Orders[i].interactable = i != (int)vm.Sort;
            }
            int index = 0;
            foreach (int id in vm.Owned)
            {
                var member = definitions[id];
                if (!cards.TryGetValue(id, out var card))
                {
                    card = Instantiate(Template, Scroll.content, false);
                    cards.Add(id, card);
                    card.gameObject.SetActive(true);
                    Face(card.GetComponentInChildren<RawImage>(true), member);
                    Listen(card, () => vm.Choose(id));
                }
                card.transform.SetSiblingIndex(index++);
                card.image.color = id == vm.Focus ? new Color(.42f,.32f,.19f) : new Color(.21f,.20f,.22f);
                Label(card, $"{GradeLabel(member.Grade)}  {member.Name}\n<color=#FFCF60>{new string('★', vm.Stars(id))}</color>" +
                    (vm.CanAwaken(id) ? "<color=#FFF7BD>☆</color>" : ""));
            }
            Detail.SetActive(vm.Focus >= 0);
            if (vm.Focus >= 0)
            {
                ShowDetail(vm, definitions[vm.Focus]);
            }
            if (vm.Results.Length == 0)
            {
                reveal?.Kill();
                Results.SetActive(false);
            }
            else if (!Results.activeSelf)
            {
                ShowResults(vm, definitions);
            }
        }

        void ShowDetail(PartyViewModel vm, CompanionConfig member)
        {
            int id = vm.Focus;
            int stars = vm.Stars(id);
            bool ready = vm.CanAwaken(id);
            Face(Portrait, member);
            Title.text = $"{GradeLabel(member.Grade)}   {member.Name}";
            Stars.text = new string('★', stars) + (ready ? "<color=#FFF7BD>☆</color>" : "") +
                $"<color=#686361>{new string('☆', 5 - stars - (ready ? 1 : 0))}</color>";
            Stats.text = $"{member.Skill}   {vm.Effect(id)}\n{vm.Stats(id, stars)}" +
                (stars < 5 ? $"\n<color=#98DDBA>다음   {vm.Stats(id, stars + 1)}</color>" : "");
            Pieces.text = $"전용 조각  {vm.Pieces(id)}" + (stars == 5 ? "    MAX" : $" / {vm.Cost(id)}");
            Awaken.interactable = ready;
            Material.interactable = vm.CanUseMaterial;
            Label(Material, $"재료 각성  ({vm.Materials})");
        }

        void ShowResults(PartyViewModel vm, IReadOnlyDictionary<int, CompanionConfig> definitions)
        {
            Results.SetActive(true);
            reveal = DOTween.Sequence().SetUpdate(true).SetAutoKill(false);
            for (int i = 0; i < Rewards.Length; i++)
            {
                var reward = Rewards[i];
                reward.SetActive(i < vm.Results.Length);
                if (!reward.activeSelf)
                {
                    continue;
                }
                var result = vm.Results[i];
                var member = definitions[result.Id];
                string item = result.First ? "첫 획득" : (result.Common ? "공용" : "전용") + $" 조각 +{vm.Duplicate}";
                Face(reward.GetComponentInChildren<RawImage>(true), member);
                reward.GetComponentInChildren<TMP_Text>(true).text =
                    $"{GradeLabel(member.Grade)}   {member.Name}\n{item}";
                ColorUtility.TryParseHtmlString("#" + colors[(int)member.Grade], out var tint);
                reward.GetComponent<Image>().color = Color.Lerp(new Color(.08f,.07f,.1f), tint, .2f);
                reward.transform.localScale = Vector3.zero;
                reveal.Insert(i * .06f, reward.transform.DOScale(1, .22f + .05f * (int)member.Grade).SetEase(Ease.OutBack));
            }
        }

        void HidePopups()
        {
            reveal?.Kill();
            reveal = null;
            Results?.SetActive(false);
            Exchange?.SetActive(false);
            Panel?.SetActive(false);
        }

        internal void Unbind()
        {
            watch?.Dispose();
            watch = null;
            HidePopups();
            foreach (var unsubscribe in cleanup)
            {
                unsubscribe();
            }
            cleanup.Clear();
            foreach (var card in cards.Values)
            {
                if (card)
                {
                    card.gameObject.SetActive(false);
                    Destroy(card.gameObject);
                }
            }
            cards.Clear();
        }

        void OnDestroy() => Unbind();
    }
}
