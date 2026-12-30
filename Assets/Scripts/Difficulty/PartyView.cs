using System;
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
        /// <summary>임시 보유한 동료 카드입니다.</summary>
        public Button[] Cards;
        /// <summary>선택 칸을 비웁니다.</summary>
        public Button Remove;
        /// <summary>편성을 바꾸지 않고 목록만 닫습니다.</summary>
        public Button Close;
        IDisposable watch;

        internal void Bind(PartyViewModel vm, PartyConfig config)
        {
            for (int i = 0; i < PartyBrick.Size; i++)
            {
                int index = i;
                Slots[i].onClick.AddListener(() => vm.Select(index));
                Cards[i].onClick.AddListener(() => vm.Place(index));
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
                    Slots[i].GetComponentInChildren<TMP_Text>().text = id < 0 ? $"+   조력자 {i+1}" : config.Members[id].Name;
                    Portrait(Cards[i], i);
                    int slot = vm.Index(i);
                    string status = slot < 0 ? "미편성" : slot == vm.Selected ? "현재 선택" : $"{slot+1}번 편성";
                    var member = config.Members[i];
                    Cards[i].GetComponentInChildren<TMP_Text>().text =
                        $"<color=#FFD68B>{member.Name}    {member.Skill}</color>      {status}\n{vm.Effect(i)}";
                    Cards[i].image.color = slot >= 0 && slot == vm.Selected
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
                    face.texture = config.Members[id].Layers[1];
                    face.uvRect = new Rect(814f / 1600, 614f / 800, 42f / 1600, 42f / 800);
                }
            }
            watch = vm.Changed.Subscribe(_ => Render());
            Render();
        }

        void OnDestroy() => watch?.Dispose();
    }
}
