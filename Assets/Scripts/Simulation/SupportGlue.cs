using System;
using System.Collections.Generic;
using TopXTop.Combat;
using TopXTop.Character;
using TMPro;
using UnityEngine;

namespace TopXTop.Simulation
{
    /// <summary>중앙 전투 시각으로 동료 연출과 출격 상태를 갱신합니다.</summary>
    public sealed class SupportGlue : IDisposable
    {
        readonly PartyBrick party;
        readonly PartyConfig config;
        readonly IReadOnlyDictionary<int, CompanionConfig> definitions;
        readonly UnityEngine.UI.Image dim;
        readonly CharacterAnimationGlue hunter;
        readonly Camera camera;
        readonly TMP_Text hud;
        readonly SpriteRenderer[] parts = new SpriteRenderer[7];
        readonly Dictionary<(Texture2D, int, int, int, int, int), Sprite> cache = new();
        readonly int[] last = { -2, -2, -2 };
        long departure = -1;
        Vector3 feet;

        /// <summary>헌터와 같은 픽셀 밀도의 표시 부품을 한 번만 준비합니다.</summary>
        public SupportGlue(PartyBrick party, PartyConfig config, CharacterAnimationGlue hunter,
            Camera camera, TMP_Text hud, IReadOnlyDictionary<int, CompanionConfig> definitions,
            UnityEngine.UI.Image dim)
        {
            this.dim = dim;
            dim.enabled = false;
            this.definitions = definitions;
            this.party = party;
            this.config = config;
            this.hunter = hunter;
            this.camera = camera;
            this.hud = hud;
            for (int i = 0; i < parts.Length; i++)
            {
                var part = new GameObject($"SupportLayer{i}").AddComponent<SpriteRenderer>();
                parts[i] = part;
                part.gameObject.layer = hunter.Body.gameObject.layer;
                part.sharedMaterial = hunter.Body.sharedMaterial;
                part.sortingLayerID = hunter.Body.sortingLayerID;
                part.sortingOrder = hunter.Body.sortingOrder + (i < 3 ? -2 : i == 3 ? -1 : 1);
                part.enabled = false;
            }
            hud.enabled = false;
        }

        internal void Hide()
        {
            dim.enabled = false;
            if (!hud.enabled && party.Active < 0)
            {
                return;
            }
            party.Cancel();
            Array.Fill(last, -2);
            foreach (var part in parts)
            {
                part.enabled = false;
            }
            hud.enabled = false;
        }

        internal void Render(long now)
        {
            int id = party.Active;
            bool refresh = !hud.enabled && id >= 0;
            for (int i = 0; i < PartyBrick.Size; i++)
            {
                int member = party.Slot(i);
                int value = member < 0 ? -2 : member == id ? -1 : (int)Math.Ceiling(party.Remaining(member, now) / 1000d);
                refresh |= value != last[i];
                last[i] = value;
            }
            if (refresh)
            {
                string text = "";
                for (int i = 0; i < last.Length; i++)
                {
                    int member = party.Slot(i);
                    if (member < 0)
                    {
                        continue;
                    }
                    string status = last[i] == -1 ? "<color=#FFD483>출격</color>" : last[i] == 0 ? "준비" : $"{last[i]}초";
                    text += $"{definitions[member].Name} {status}    ";
                }
                hud.text = $"<mark=#100F0DDD>    {text}</mark>";
                hud.enabled = text.Length > 0;
            }
            foreach (var part in parts)
            {
                part.enabled = false;
            }
            dim.enabled = false;
            if (id < 0)
            {
                return;
            }
            int frame = party.Frame;
            var memberConfig = definitions[id];
            var sheets = memberConfig.Layers;
            if (memberConfig.Grade == CompanionGrade.Legendary && party.Cast)
            {
                long age = party.Elapsed(now) - memberConfig.Cast * PartyBrick.FrameMs;
                if (age < config.DimMs)
                {
                    dim.color = new Color(0, 0, 0, config.DimAlpha * (1 - age / (float)config.DimMs));
                    dim.enabled = true;
                }
            }
            if (departure != party.Departure)
            {
                departure = party.Departure;
                feet = hunter.transform.position + Vector3.down * .175f;
                float left = camera.ViewportToWorldPoint(new Vector3(.05f, .5f, 10)).x;
                feet.x = Mathf.Min(feet.x - .31f, Mathf.Max(feet.x - .45f, left));
            }

            int fadeMs = memberConfig.FadeMs;
            int firstPixel = memberConfig.FirstPixel;
            float alpha = fadeMs > 0
                ? Mathf.SmoothStep(0, 1, (party.Elapsed(now) - firstPixel * PartyBrick.FrameMs) / (float)fadeMs)
                : 1f;
            foreach (var part in parts)
            {
                part.color = new Color(1, 1, 1, alpha);
            }
            Draw(3, sheets[1], frame, feet);
            Vector3 impact = new Vector3(party.Center - .82f, feet.y, feet.z);
            DrawEffects(memberConfig, sheets[0], frame, 0, impact);
            DrawEffects(memberConfig, sheets[2], frame, 4, impact);
        }

        // 시트 원점에서 발과 표적까지 82px입니다. 잘라낸 조각도 원래 셀 기준을 유지합니다.
        void DrawEffects(CompanionConfig member, Texture2D sheet, int frame, int slot, Vector3 impact)
        {
            foreach (var segment in member.Segments)
            {
                if (segment.Front != (slot != 0) || frame < segment.Start || frame > segment.End)
                {
                    continue;
                }
                int w = segment.FixedSize.x;
                int h = segment.FixedSize.y;
                if (w > 0 && h > 0)
                {
                    Draw(slot, sheet, frame, feet, 0, 0, w, h);
                }
                if (!party.Cast)
                {
                    return;
                }
                var anchor = segment.Travel == 0 ? impact :
                    Vector3.Lerp(feet, impact, (frame - segment.Start) / (float)segment.Travel);
                if (h < 100)
                {
                    Draw(slot + 1, sheet, frame, anchor, 0, h, 160, 100 - h);
                }
                if (w < 160 && h > 0)
                {
                    Draw(slot + 2, sheet, frame, anchor, w, 0, 160 - w, h);
                }
                return;
            }
            Draw(slot, sheet, frame, feet);
        }

        void Draw(int index, Texture2D sheet, int frame, Vector3 anchor,
            int left = 0, int bottom = 0, int width = 160, int height = 100)
        {
            var key = (sheet, frame, left, bottom, width, height);
            if (!cache.TryGetValue(key, out var sprite))
            {
                var cell = new Rect(frame % 10 * 160 + left, (7 - frame / 10) * 100 + bottom, width, height);
                sprite = Sprite.Create(sheet, cell, Vector2.zero, 100, 0, SpriteMeshType.FullRect);
                cache.Add(key, sprite);
            }
            var part = parts[index];
            part.sprite = sprite;
            part.transform.position = anchor + new Vector3((left - 35) * .01f, (bottom - 17) * .01f, 0);
            part.enabled = true;
        }

        /// <summary>씬 전환 시 동적 시트 조각과 렌더러를 정리합니다.</summary>
        public void Dispose()
        {
            foreach (var part in parts)
            {
                if (part)
                {
                    UnityEngine.Object.Destroy(part.gameObject);
                }
            }
            if (dim)
            {
                dim.enabled = false;
            }
            foreach (var sprite in cache.Values)
            {
                UnityEngine.Object.Destroy(sprite);
            }
        }
    }
}
