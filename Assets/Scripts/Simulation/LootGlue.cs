using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using TopXTop.Player;

namespace TopXTop.Simulation
{
    /// <summary>사망 지점을 HUD 좌표로 투영하고 보상 종류별 목적지에 흡수합니다.</summary>
    public sealed class LootGlue
    {
        readonly CombatPresentationConfig cfg;
        readonly Camera camera;
        readonly LootGraphic graphic;
        readonly RectTransform coin, bag;
        readonly List<LootBrick> items = new List<LootBrick>();
        internal LootGlue(CombatPresentationConfig config, Camera camera, LootGraphic graphic, RectTransform coin, RectTransform bag)
        {
            cfg = config;
            this.camera = camera;
            this.graphic = graphic;
            this.coin = coin;
            this.bag = bag;
        }

        internal void Award(float x, float y, int gold, SwordId? sword)
        {
            if (gold > 0)
                {
                items.Add(new LootBrick { X = x, Y = y });
            }
            if (sword.HasValue)
                {
                items.Add(new LootBrick { X = x, Y = y, Sword = sword });
            }
        }

        internal void Advance(float dt, float hunter)
        {
            if (items.Count == 0)
            {
                return;
            }
            graphic.Icons.Clear();
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                var screen = camera.WorldToScreenPoint(new Vector3(item.X, item.Y, 0));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(graphic.rectTransform, screen, null, out var origin);
                item.Step(
                    dt,
                    hunter,
                    origin.x + (item.Sword.HasValue ? 1 : -1) * cfg.LootSize * .64f * item.Fall,
                    cfg.LootFall,
                    cfg.LootWait,
                    cfg.LootFly);
                var target = item.Sword.HasValue ? bag : coin;
                if (item.Flight >= 1)
                {
                    items.RemoveAt(i);
                    target.DOKill();
                    target.localScale = Vector3.one;
                    target.DOPunchScale(Vector3.one * .24f, .22f, 2);
                    continue;
                }

                items[i] = item;
                if (item.Passed)
                {
                    origin.x = item.FixedX;
                }
                else
                {
                    origin.x += (item.Sword.HasValue ? 1 : -1) * cfg.LootSize * .64f * item.Fall;
                }
                origin.y += cfg.LootHeight * item.Arc + 32 * (1 - item.Fall);
                var end = (Vector2)graphic.rectTransform.InverseTransformPoint(target.TransformPoint(target.rect.center));
                graphic.Icons.Add((Vector2.Lerp(origin, end, item.Flight * item.Flight), cfg.LootSize, item.Sword));
            }

            graphic.SetVerticesDirty();
        }

        internal void Clear()
        {
            items.Clear();
            if (graphic)
            {
                graphic.Icons.Clear();
                graphic.SetVerticesDirty();
            }

            Reset(coin);
            Reset(bag);
        }

        static void Reset(RectTransform target)
        {
            if (!target)
            {
                return;
            }
            target.DOKill();
            target.localScale = Vector3.one;
        }
    }
}
