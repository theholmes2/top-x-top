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
        readonly CharacterAnimationGlue hunter;
        readonly Camera camera;
        readonly TMP_Text hud;
        readonly SpriteRenderer[] parts = new SpriteRenderer[7];
        readonly Dictionary<(Texture2D, int, int, int, int, int), Sprite> cache = new();
        readonly int[] last = { -2, -2, -2 };
        long departure = -1;
        Vector3 feet;

        /// <summary>헌터와 같은 픽셀 밀도의 표시 부품을 한 번만 준비합니다.</summary>
        public SupportGlue(PartyBrick party, PartyConfig config, CharacterAnimationGlue hunter, Camera camera, TMP_Text hud)
        {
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
                    text += $"{config.Members[member].Name} {status}    ";
                }
                hud.text = $"<mark=#100F0DDD>    {text}</mark>";
                hud.enabled = text.Length > 0;
            }
            foreach (var part in parts)
            {
                part.enabled = false;
            }
            if (id < 0)
            {
                return;
            }
            int frame = party.Frame;
            var sheets = config.Members[id].Layers;
            if (departure != party.Departure)
            {
                departure = party.Departure;
                feet = hunter.transform.position + Vector3.down * .175f;
                float left = camera.ViewportToWorldPoint(new Vector3(.05f, .5f, 10)).x;
                feet.x = Mathf.Min(feet.x - .31f, Mathf.Max(feet.x - .45f, left));
            }

            // 궁수 본체의 첫 불투명 픽셀은 1번 프레임에서 나타납니다.
            int fadeMs = config.Members[id].FadeMs;
            int firstPixel = id == 0 ? 1 : 0;
            float alpha = fadeMs > 0
                ? Mathf.SmoothStep(0, 1, (party.Elapsed(now) - firstPixel * PartyBrick.FrameMs) / (float)fadeMs)
                : 1f;
            foreach (var part in parts)
            {
                part.color = new Color(1, 1, 1, alpha);
            }
            Draw(3, sheets[1], frame, feet);
            Vector3 impact = new Vector3(party.Center - .82f, feet.y, feet.z);
            DrawEffects(id, sheets[0], frame, 0, impact);
            DrawEffects(id, sheets[2], frame, 4, impact);
        }

        // 시트 원점에서 발과 표적까지 82px입니다. 잘라낸 조각도 원래 셀 기준을 유지합니다.
        void DrawEffects(int id, Texture2D sheet, int frame, int slot, Vector3 impact)
        {
            bool back = slot == 0;
            if (id == 1 && frame >= 39 && frame <= 46)
            {
                // 마법진은 왼쪽 아래, 메테오는 위쪽, 착탄 예고는 오른쪽 아래입니다.
                Draw(slot, sheet, frame, feet, 0, 0, 74, 60);
                if (party.Cast)
                {
                    Draw(slot + 1, sheet, frame, impact, 0, 60, 160, 40);
                    Draw(slot + 2, sheet, frame, impact, 74, 0, 86, 60);
                }
                return;
            }
            bool split = id switch
            {
                0 => !back && frame >= 67,
                1 => back ? frame == 68 || frame == 69 : frame == 67 || frame == 68,
                _ => frame >= 40 && frame <= 66
            };
            if (split)
            {
                Draw(slot, sheet, frame, feet, 0, 0, 76, 100);
                if (party.Cast)
                {
                    Draw(slot + 1, sheet, frame, impact, 76, 0, 84, 100);
                }
                return;
            }
            if (id == 0 && !back && frame >= 40)
            {
                if (party.Cast)
                {
                    // 화살은 발사대에서 시작해 공백 프레임 전에 고정 표적 좌표계로 넘어갑니다.
                    Draw(slot, sheet, frame, Vector3.Lerp(feet, impact, Mathf.InverseLerp(40, 49, frame)));
                }
                return;
            }
            if (id == 1 && frame >= 47 && frame <= (back ? 67 : 66))
            {
                if (party.Cast)
                {
                    Draw(slot, sheet, frame, impact);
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
            foreach (var sprite in cache.Values)
            {
                UnityEngine.Object.Destroy(sprite);
            }
        }
    }
}
