using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TopXTop.Player;
using TopXTop.Enemy;
using R3;

namespace TopXTop.Difficulty
{
    /// <summary>집에서만 난이도별 적과 실제 획득 가능한 검 목록을 미리 보여 줍니다.</summary>
    public sealed class CityPopupView : MonoBehaviour
    {
        /// <summary>도시 창입니다.</summary>
        [SerializeField] internal PanelGlue cityPreviewPrefab;
        /// <summary>몬스터 행입니다.</summary>
        [SerializeField] internal PanelGlue enemyRowPrefab;
        /// <summary>난이도 선택 항목입니다.</summary>
        [SerializeField] internal PanelGlue difficultyOptionPrefab;
        IDisposable state, selection;
        readonly List<GameObject> pages = new List<GameObject>();
        internal void Bind(
            LocationViewModel place,
            DifficultySelectionViewModel vm,
            IReadOnlyDictionary<int, DifficultyConfig> configs,
            EnemyCatalogConfig enemies,
            WeaponCatalogConfig swords, PartyViewModel party, IReadOnlyDictionary<int, TopXTop.Combat.CompanionConfig> config)
        {
            Unbind();
            if (!cityPreviewPrefab || !difficultyOptionPrefab || !enemyRowPrefab ||
                !cityPreviewPrefab.content || !cityPreviewPrefab.enemyList ||
                !enemyRowPrefab.portrait || !enemyRowPrefab.rewards || !enemyRowPrefab.rewardIcon)
            {
                throw new InvalidOperationException("도시 화면과 난이도·몬스터 행 참조를 확인하세요.");
            }
            cityPreviewPrefab.Validate(false,
                PanelAction.Cancel,
                PanelAction.Enter);
            enemyRowPrefab.Validate(true);
            difficultyOptionPrefab.Validate(false,
                PanelAction.Select);
            var panel = Instantiate(cityPreviewPrefab, transform, false);
            pages.Add(panel.gameObject);
            panel.GetComponent<PartyView>().Bind(party, config);
            panel.Connect(PanelAction.Cancel, place.City);
            panel.Connect(PanelAction.Enter, vm.Confirm);
            var options = new Dictionary<int, Button>();
            var details = new Dictionary<int, List<GameObject>>();
            foreach (int id in vm.DifficultyIds)
            {
                var option = Instantiate(difficultyOptionPrefab, panel.content, false);
                options[id] = option.Connect(PanelAction.Select, () => vm.Select(id), $"난이도 {id}");
                details[id] = new List<GameObject>();
                foreach (var entry in configs[id].Enemies)
                {
                    foreach (var def in enemies.Entries)
                    {
                        if (def.Id != entry.Id)
                        {
                            continue;
                        }
                        var row = Instantiate(enemyRowPrefab, panel.enemyList, false);
                        details[id].Add(row.gameObject);
                        row.portrait.texture = def.Prefab.Body.sprite.texture;
                        // 투명 여백만 줄이고 인접 셀이나 시트 반대편이 보이지 않게 합니다.
                        var sprite = def.Prefab.Body.sprite;
                        var uv = def.StatsConfig.PortraitUV;
                        var pixels = sprite.rect;
                        float width = sprite.texture.width;
                        float height = sprite.texture.height;
                        var crop = Rect.MinMaxRect(
                            Mathf.Max(uv.xMin, pixels.xMin / width),
                            Mathf.Max(uv.yMin, pixels.yMin / height),
                            Mathf.Min(uv.xMax, pixels.xMax / width),
                            Mathf.Min(uv.yMax, pixels.yMax / height));
                        row.portrait.uvRect = crop;
                        var area = row.portrait.rectTransform;
                        float scale = Mathf.Min(area.rect.width / (crop.width * width),
                            area.rect.height / (crop.height * height));
                        area.sizeDelta = new Vector2(crop.width * width, crop.height * height) * scale;
                        foreach (var reward in def.StatsConfig.Drops)
                        {
                            if (reward.Chance > 0)
                            {
                                var template = row.rewardIcon.transform.parent;
                                var item = Instantiate(template, template.parent, false);
                                item.gameObject.SetActive(true);
                                item.GetComponentInChildren<Image>().sprite = swords.Icon(reward.Id);
                                item.GetComponentInChildren<TMP_Text>().text =
                                    Array.Find(swords.Swords, d => d.Id == reward.Id).Name;
                            }
                        }

                        string name = def.Id switch
                        {
                            EnemyId.Slime => "슬라임",
                            EnemyId.Wolf => "늑대",
                            EnemyId.Golem => "골렘",
                            EnemyId.Rat => "쥐",
                            EnemyId.Goblin => "고블린",
                            _ => def.Id.ToString()};
                        row.body.text = name;
                        row.rewardIcon.transform.parent.gameObject.SetActive(false);
                    }
                }
            }

            selection = vm.Values.Subscribe(value =>
            {
                foreach (var pair in details)
                {
                    foreach (var row in pair.Value)
                    {
                        row.SetActive(pair.Key == value.Selected);
                    }
                    options[pair.Key].interactable = pair.Key != value.Selected;
                }
            });
            void Render() => gameObject.SetActive(place.Choosing && !place.Busy);
            state = place.Changed.Subscribe(_ => Render());
            Render();
        }

        internal void Unbind()
        {
            state?.Dispose();
            selection?.Dispose();
            foreach (var page in pages)
            {
                if (page)
                {
                    page.SetActive(false);
                    Destroy(page);
                }
            }

            pages.Clear();
        }

        void OnDestroy() => Unbind();
    }
}
