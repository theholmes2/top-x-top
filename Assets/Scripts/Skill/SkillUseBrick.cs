using System;
using TopXTop.Character;
using TopXTop.Combat;

namespace TopXTop.Skill
{
    /// <summary>
    /// 한 캐릭터의 한 스킬에 대한 사용 검사와 다음 사용 시각을 소유합니다.
    /// 요청마다 받은 대상을 공격하며, 대상 교체와 무관하게 쿨타임을 유지합니다.
    /// </summary>
    public sealed class SkillUseBrick
    {
        /// <summary>공격자의 현재 능력치로 피해를 한 번 적용하는 효과입니다.</summary>
        private readonly AttackBrick attack;

        /// <summary>실제 동작을 시작한 시각부터 다음 시작까지의 최소 간격입니다. 단위는 밀리초입니다.</summary>
        private readonly int cooldownMs;

        /// <summary>현재 헌터만 사용하는 단계별 타격 설정입니다.</summary>
        readonly SkillStage[] stages;
        readonly Random random = new Random();
        int activePower;
        int next;
        long expires;
        internal int Active { get; private set; }
        internal bool Critical { get; private set; }
        internal int Hits => stages[Active].Hits;
        internal int Count => stages.Length;
        internal SkillStage Definition(int index) => stages[index];
        internal int Stage(long at) => at < expires ? next : 0;
        internal long Ready(long at) => Stage(at) == 0 ? NextUseAtMs : 0;
        internal void ResetChain() => next = 0;
        public long NextUseAtMs { get; private set; }

        /// <summary>단타도 한 단계로 구성합니다.</summary>
        public SkillUseBrick(AttackBrick attack, int cooldownMs, int powerPermille)
            : this(attack, cooldownMs, new SkillStage(powerPermille, 1, 3000, 0))
        {
        }

        /// <summary>시전자 한 명의 연계 시계와 독립적인 단계 정의를 보관합니다.</summary>
        public SkillUseBrick(AttackBrick attack, int cooldownMs, params SkillStage[] stages)
        {
            if (cooldownMs < 1 || stages == null || stages.Length < 1 ||
                Array.Exists(stages, step => step.Hits < 1))
            {
                throw new ArgumentException("스킬 단계 또는 쿨타임 오류");
            }
            this.attack = attack ?? throw new ArgumentNullException(nameof(attack));
            this.cooldownMs = cooldownMs;
            this.stages = (SkillStage[])stages.Clone();
        }

        internal int CooldownMs => cooldownMs;
        internal float LastSpeed { get; private set; } = 1f;
        internal long LastInterval => (long)Math.Ceiling(cooldownMs / (double)LastSpeed);

        /// <summary>실제 시작 시 단계를 고정하고 첫 단계만 쿨을 소비합니다. 실패 시 기존 상태를 유지합니다.</summary>
        internal bool TryStart(long nowMs, CharacterState target, float speed = 1f,
            int extraCrit = 0, int extraDamage = 0)
        {
            if (!CanUse(nowMs, target))
            {
                return false;
            }
            if (!(speed > 0 && speed <= 1))
            {
                return false;
            }
            long interval = (long)Math.Ceiling(cooldownMs / (double)speed);
            int index = Stage(nowMs);
            if (index == 0 && nowMs > long.MaxValue - interval)
            {
                return false;
            }
            if (index == 0)
            {
                LastSpeed = speed;
                NextUseAtMs = nowMs + interval;
            }
            Active = index;
            var step = stages[index];
            int chance = Math.Min(100, step.CritPercent + extraCrit);
            Critical = chance > 0 && random.Next(100) < chance;
            activePower = (int)Math.Min(int.MaxValue, (long)step.Power * (100 + extraDamage) / 100);
            next = (index + 1) % stages.Length;
            expires = AttackTimingBrick.AddTime(nowMs, step.WindowMs);
            return true;
        }

        /// <summary>서로 다른 공격자와 대상이 모두 생존하면 true, 대상 누락·자기 공격·사망이면 false입니다. 거리와 쿨타임은 별도로 검사합니다.</summary>
        internal bool ValidTarget(CharacterState target) => attack.CanAttack(target);

        /// <summary>시작한 스킬의 피해를 한 대상에 적용하면 0 피해도 true, 대상이 유효하지 않으면 false입니다. 쿨타임은 다시 소비하지 않습니다.</summary>
        internal bool ApplyHit(CharacterState target, out int damage)
        {
            return ApplyHit(target, out damage, out _);
        }

        internal bool ApplyHit(CharacterState target, out int damage, out int perHit)
        {
            return attack.TryStage(target, activePower, Hits, Critical, out damage, out perHit);
        }

        /// <summary>유효한 대상에 연계가 가능하거나 첫 단계 쿨이 끝났으면 true입니다. 검사만으로 연계를 소비하지 않습니다.</summary>
        public bool CanUse(long atMs, CharacterState target)
        {
            return atMs >= Ready(atMs) && (Stage(atMs) != 0 || atMs <= long.MaxValue - cooldownMs) && attack.CanAttack(target);
        }

        /// <summary>피해량이 필요 없는 호출자에게 스킬 실행 성공 여부를 제공합니다.</summary>
        /// <param name="nowMs">호출자가 공급한 게임 시각입니다.</param>
        /// <param name="target">이번 공격 대상입니다.</param>
        public bool TryUse(long nowMs, CharacterState target)
        {
            return TryUse(nowMs, target, out _);
        }

        /// <summary>
        /// 즉시 사용 경로에서 동작 시작과 한 대상의 피해 적용을 연달아 처리합니다.
        /// 0피해 성공도 쿨타임을 소비하며, 대상·생존·쿨타임 실패는 다음 시각을 바꾸지 않습니다.
        /// </summary>
        /// <param name="nowMs">Unity가 아닌 호출 측에서 공급한 0 이상의 정수 밀리초 시각입니다.</param>
        /// <param name="target">현재 요청의 대상입니다. null·사망 대상은 공격하지 않습니다.</param>
        /// <returns>공격 효과가 한 번 성공했으면 true, 사용할 수 없으면 false입니다.</returns>
        /// <exception cref="ArgumentOutOfRangeException">음수이거나 다음 시각이 long 범위를 넘는 요청입니다.</exception>
        /// <param name="appliedDamage">실제 체력 감소량입니다. 실패 또는 피해 없는 성공이면 0입니다.</param>
        public bool TryUse(long nowMs, CharacterState target, out int appliedDamage)
        {
            appliedDamage = 0;
            if (nowMs < 0 || nowMs > long.MaxValue - cooldownMs)
            {
                throw new ArgumentOutOfRangeException(nameof(nowMs));
            }

            return TryStart(nowMs, target) && ApplyHit(target, out appliedDamage);
        }
    }
}
