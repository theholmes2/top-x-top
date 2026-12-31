using System;
using System.Collections.Generic;
using R3;
using TMPro;
using TopXTop.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Difficulty
{
    /// <summary>도시 창 하단의 편성 슬롯과 그 안에서만 여는 보유 동료 목록입니다.</summary>
    public sealed class PartyView : MonoBehaviour
    {
        /// <summary>플레이어를 포함한 현재 인원입니다.</summary>
        public TMP_Text Count;
        /// <summary>지원 동료 세 칸입니다.</summary>
        public Button[] Slots;
        /// <summary>동료 선택 중에만 입력을 받는 덮개입니다.</summary>
        public GameObject Picker;
        /// <summary>선택 중인 파티 위치입니다.</summary>
        public TMP_Text Title;
        /// <summary>처음 얻은 조력자마다 복제할 편성 카드입니다.</summary>
        public Button Template;
        /// <summary>세 칸과 독립된 보유 목록의 스크롤입니다.</summary>
        public ScrollRect Scroll;
        /// <summary>미보유 시 집에서 뽑도록 안내합니다.</summary>
        public TMP_Text Empty;
        readonly Dictionary<int, Button> cards = new();
        /// <summary>선택 칸을 비웁니다.</summary>
        public Button Remove;
        /// <summary>편성을 바꾸지 않고 목록만 닫습니다.</summary>
        public Button Close;
        IDisposable watch;

        internal void Bind(PartyViewModel vm, IReadOnlyDictionary<int, CompanionConfig> config)
        {
            for (int i = 0; i < PartyBrick.Size; i++)
            {
                int index = i;
                Slots[i].onClick.AddListener(() => vm.Select(index));
            }
            Remove.onClick.AddListener(() => vm.Place(-1));
            Close.onClick.AddListener(() => vm.Select(-1));
            void Render()
            {
                int count = 1;
                Picker.SetActive(vm.Selected >= 0);
                Title.text = $"조력자 선택   /   {vm.Selected + 1}번 자리";
                Remove.interactable = vm.Selected >= 0 && vm.Slot(vm.Selected) >= 0;
                for (int i = 0; i < PartyBrick.Size; i++)
                {
                    int id = vm.Slot(i);
                    if (id >= 0)
                    {
                        count++;
                    }
                    Portrait(Slots[i], id);
                    Slots[i].GetComponentInChildren<TMP_Text>().text = id < 0 ? $"+   조력자 {i+1}" : config[id].Name;
                }
                Empty.gameObject.SetActive(vm.Owned.Count == 0);
                foreach (int id in vm.Owned)
                {
                    if (!cards.TryGetValue(id, out var card))
                    {
                        card = Instantiate(Template, Scroll.content, false);
                        card.onClick.AddListener(() => vm.Place(id));
                        card.gameObject.SetActive(true);
                        cards.Add(id, card);
                        Portrait(card, id);
                    }
                    card.transform.SetAsLastSibling();
                    int slot = vm.Index(id);
                    string status = slot < 0 ? "미편성" : slot == vm.Selected ? "현재 선택" : $"{slot+1}번 편성";
                    var member = config[id];
                    card.GetComponentInChildren<TMP_Text>(true).text =
                        $"{CompanionView.GradeLabel(member.Grade)}  {member.Name}  {vm.Stars(id)}성    {status}\n{member.Skill}   {vm.Effect(id)}";
                    card.image.color = slot >= 0 && slot == vm.Selected
                        ? new Color(.48f,.35f,.16f) : new Color(.26f,.24f,.21f);
                }
                Count.text = $"출전   {count} / 4";
            }
            void Portrait(Button button, int id)
            {
                var face = button.GetComponentInChildren<RawImage>(true);
                face.enabled = id >= 0;
                if (id >= 0)
                {
                    CompanionView.Face(face, config[id]);
                }
            }
            watch = vm.Changed.Subscribe(_ => Render());
            Render();
        }

        void OnDestroy() => watch?.Dispose();
    }
}
