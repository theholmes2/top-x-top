using System;
using System.Collections.Generic;

namespace TopXTop.Player
{
    /// <summary>전투 검증과 분리한 개발용 클라이언트 진행도입니다.</summary>
    internal sealed class ProgressSnapshot
    {
        public int schema, level, stats, skills, invested;
        public long xp, gold;
        public List<Stack> weapons = new();

        internal sealed class Stack
        {
            public int id, rank, quantity, slot;
            public long order;
            public bool equipped, locked, fresh;
            internal WeaponKey Key => new WeaponKey((SwordId)id, rank);
        }
    }
}
