using System;
using TopXTop.Player;

namespace TopXTop.Simulation
{
    /// <summary>지급과 무관하게 낙하, 통과, 흡수 진행률만 계산합니다.</summary>
    internal struct LootBrick
    {
        internal SwordId? Sword;
        internal float X, Y, Age, Flight, FixedX;
        internal bool Passed;
        internal float Fall { get; private set; }
        internal float Arc => 4 * Fall * (1 - Fall);

        internal void Step(float dt, float hunter, float screenX, float fall, float timeout, float absorb)
        {
            float last = Age;
            Age += dt;
            Fall = Math.Min(1, Age / fall);
            if (!Passed && (hunter >= X || Age >= timeout))
            {
                Passed = true;
                FixedX = screenX;
            }

            if (Passed && Age >= fall)
            {
                Flight = Math.Min(1, Flight + (Age - Math.Max(last, fall)) / absorb);
            }
        }
    }
}
