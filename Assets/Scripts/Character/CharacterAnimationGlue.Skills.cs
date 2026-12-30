using System.Collections.Generic;
using TopXTop.Skill;
using UnityEngine;

namespace TopXTop.Character
{
    /// <summary>헌터 위치에 고정된 세 레이어를 전투 시계에 맞춰 샘플링합니다.</summary>
    public sealed partial class CharacterAnimationGlue
    {
        readonly Dictionary<string, SkillConfig.Step[]> motions = new();
        readonly Dictionary<(Texture2D, int), Sprite> frames = new();
        SpriteRenderer[] layers;
        SkillConfig.Step current;

        internal void RegisterMotion(string id, SkillConfig.Step[] steps)
        {
            foreach (var step in steps)
            {
                if (step.Layers == null || step.Layers.Length == 0)
                {
                    continue;
                }
                if (step.Layers.Length != 3 || step.Contact < 1 || step.Contact > 38 ||
                    System.Array.Exists(step.Layers, sheet => !sheet || sheet.width != 1280 || sheet.height != 500))
                {
                    throw new System.ArgumentException($"{id} 모션 시트와 접촉 프레임을 확인하세요.");
                }
            }
            motions[id] = steps;
        }

        internal void BeginSkill(string id, int index)
        {
            EndSkill();
            if (motions.TryGetValue(id, out var steps) && steps[index].Layers?.Length == 3)
            {
                current = steps[index];
            }
        }

        internal bool SampleSkill(float progress, bool recovery)
        {
            if (current == null)
            {
                return false;
            }
            if (layers == null)
            {
                layers = new SpriteRenderer[3];
                for (int i = 0; i < layers.Length; i++)
                {
                    var layer = new GameObject($"SkillLayer{i}").AddComponent<SpriteRenderer>();
                    layer.gameObject.layer = body.gameObject.layer;
                    layer.transform.SetParent(body.transform, false);
                    layer.sortingLayerID = body.sortingLayerID;
                    layer.sortingOrder = body.sortingOrder + i - 1;
                    layer.sharedMaterial = body.sharedMaterial;
                    layers[i] = layer;
                }
            }
            int frame = Mathf.RoundToInt(recovery ? Mathf.Lerp(current.Contact, 39, progress)
                : Mathf.Lerp(0, current.Contact, progress));
            for (int i = 0; i < layers.Length; i++)
            {
                var sheet = current.Layers[i];
                if (!frames.TryGetValue((sheet, frame), out var sprite))
                {
                    var cell = new Rect(frame % 8 * 160, (4 - frame / 8) * 100, 160, 100);
                    sprite = Sprite.Create(sheet, cell, new Vector2(52f / 160, .345f), 100, 0, SpriteMeshType.FullRect);
                    frames.Add((sheet, frame), sprite);
                }
                layers[i].sprite = sprite;
                layers[i].flipX = body.flipX;
                layers[i].enabled = true;
            }
            body.forceRenderingOff = true;
            return true;
        }

        void EndSkill()
        {
            current = null;
            if (layers == null)
            {
                return;
            }
            body.forceRenderingOff = false;
            foreach (var layer in layers)
            {
                layer.enabled = false;
            }
        }

        void OnDestroy()
        {
            foreach (var sprite in frames.Values)
            {
                Destroy(sprite);
            }
        }
    }
}
