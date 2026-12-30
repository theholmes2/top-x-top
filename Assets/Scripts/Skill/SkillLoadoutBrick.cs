using System;
using TopXTop.Difficulty;

namespace TopXTop.Skill
{
    /// <summary>보유 스킬과 분리한 자동 한 칸과 수동 네 칸의 장착 순서와 장소별 변경 권한입니다.</summary>
    public sealed class SkillLoadoutBrick
    {
        internal const int Size = 5;
        readonly SkillCatalog catalog;
        readonly LocationBrick location;
        readonly string[] ids = new string[Size];
        internal event Action Changed;
        internal bool Editable => !location.Busy && !location.Choosing && location.Current == LocationType.Home;
        internal bool Visible => Editable || location.InCity;
        internal string At(int slot) => (uint)slot < Size ? ids[slot] : null;
        internal int Index(string id) => id == null ? -1 : Array.IndexOf(ids, id);

        /// <summary>시작 슬롯에 등록된 ID만 중복 없이 배치합니다.</summary>
        public SkillLoadoutBrick(SkillCatalog catalog, LocationBrick location, string[] initial)
        {
            this.catalog = catalog;
            this.location = location;
            if (initial == null || initial.Length != Size)
            {
                throw new ArgumentException("시작 스킬은 자동 한 칸과 수동 네 칸으로 설정하세요.");
            }
            for (int i = 0; i < Size; i++)
            {
                string id = initial[i];
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }
                if (!catalog.Contains(id) || Index(id) >= 0)
                {
                    throw new ArgumentException($"시작 스킬 중복 또는 미등록: {id}");
                }
                ids[i] = id;
            }
        }

        internal bool CanPlace(string id, int slot) =>
            Editable && (uint)slot < Size && catalog.Contains(id) && ids[slot] != id;

        internal bool Place(string id, int slot)
        {
            if (!CanPlace(id, slot))
            {
                return false;
            }
            int previous = Index(id);
            if (previous >= 0)
            {
                ids[previous] = ids[slot];
            }
            ids[slot] = id;
            Changed?.Invoke();
            return true;
        }

        internal bool Remove(string id)
        {
            int index = Index(id);
            if (!Editable || index < 0)
            {
                return false;
            }
            ids[index] = null;
            Changed?.Invoke();
            return true;
        }
    }
}
