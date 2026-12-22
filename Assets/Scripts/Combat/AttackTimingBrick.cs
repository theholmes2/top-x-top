using System;

namespace TopXTop.Combat
{
    /// <summary>캐릭터 하나의 공격 예약·선딜·연계·후딜을 게임 시각만으로 관리합니다.</summary>
    public sealed class AttackTimingBrick
    {
        /// <summary>모션별 접촉 시간의 독립 복사본입니다.</summary>
        private readonly int[] contactMs;

        /// <summary>타격 성공 후 보장할 후딜 밀리초입니다.</summary>
        private readonly int recoveryMs;

        /// <summary>선딜을 표시할 최소 남은 밀리초입니다.</summary>
        private readonly int minimumWindupMs;
        private readonly int compressionMs;
        private long recoveryStart;
        internal bool Started { get; private set; }

        internal void MarkStarted() => Started = true;

        internal long NextStart(long now, long ready)
        {
            long end = Started ? AddTime(strikeAtMs, recoveryMs) : RecoveryUntilMs;
            return Math.Max(Math.Max(now, ready), end);
        }

        /// <summary>예약한 타격 시각이며 -1은 미예약입니다.</summary>
        private long strikeAtMs = -1;

        /// <summary>표시하기 시작한 선딜의 시각이며 -1은 미시작입니다.</summary>
        private long windupStartedAtMs = -1;

        /// <summary>성공한 공격의 후딜 종료 게임 시각입니다.</summary>
        public long RecoveryUntilMs { get; private set; }

        /// <summary>현재 후딜의 모션 번호이며 0은 표시할 후딜이 없다는 뜻입니다.</summary>
        public int RecoveryStage { get; private set; }

        /// <summary>다음 성공 공격에 사용할 1~3 모션 번호입니다.</summary>
        public int NextAttack { get; private set; } = 1;

        /// <summary>현재 모션의 접촉 시간 밀리초입니다.</summary>
        public int ContactMs => GetContactMs(NextAttack);

        /// <summary>선딜 표시가 시작되었는지 제공합니다.</summary>
        public bool HasWindup => windupStartedAtMs >= 0;

        /// <summary>타격 예약이 존재하는지 제공합니다.</summary>
        public bool HasReservation => strikeAtMs >= 0;

        /// <summary>Config에서 받은 모션별 접촉·공통 후딜·최소 선딜 시간을 검증합니다.</summary>
        public AttackTimingBrick(
            int firstContactMs,
            int secondContactMs,
            int thirdContactMs,
            int recoveryMs,
            int minimumWindupMs, int compressionMs = 50)
        {
            if (firstContactMs <= 0 || secondContactMs <= 0 || thirdContactMs <= 0 ||
                recoveryMs < 0 || minimumWindupMs <= 0 || compressionMs < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(firstContactMs), "공격 시간 설정을 확인해야 합니다.");
            }

            contactMs = new [] { firstContactMs, secondContactMs, thirdContactMs };
            this.recoveryMs = recoveryMs;
            this.minimumWindupMs = minimumWindupMs;
            this.compressionMs = compressionMs;
        }

        /// <summary>지정한 1~3 모션의 접촉 시간 밀리초를 제공합니다.</summary>
        public int GetContactMs(int stage)
        {
            if (stage < 1 || stage > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(stage));
            }

            return contactMs[stage - 1];
        }

        /// <summary>후딜 중인지 확인하고 끝났다면 표시 모션을 해제합니다.</summary>
        public bool AdvanceRecovery(long nowMs, out float progress)
        {
            progress = 0f;
            if (RecoveryStage == 0)
            {
                return false;
            }

            if (nowMs >= RecoveryUntilMs)
            {
                RecoveryStage = 0;
                return false;
            }

            progress = Math.Max(0, nowMs - recoveryStart) / (float)recoveryMs;
            return true;
        }

        /// <summary>후딜 경계를 가로지르는 프레임의 실제 이동 가능 초를 구합니다.</summary>
        public double GetMovementSeconds(long nowMs, float deltaSeconds)
        {
            if (nowMs < 0 || deltaSeconds < 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            }

            long timeAfterRecoveryMs = Math.Max(0L, nowMs - RecoveryUntilMs);
            return Math.Min(deltaSeconds, timeAfterRecoveryMs / 1000d);
        }

        /// <summary>현재 시각·후딜 종료·쿨타임 종료 중 가장 늦은 시작 시각에 선딜을 더해 접촉 시각을 구합니다.</summary>
        public long GetStationaryStrikeAt(long nowMs, long nextUseAtMs)
        {
            return AddTime(NextStart(nowMs, nextUseAtMs), ContactMs);
        }

        /// <summary>대시 도착 시각을 밀리초로 올림하고 현재 시각과 스킬 준비 시각을 모두 지킵니다.</summary>
        public static long GetDashStrikeAt(long nowMs, long nextUseAtMs, decimal planStartMs, double arrivalSeconds)
        {
            if (planStartMs < 0m || planStartMs > nowMs || nextUseAtMs < 0 ||
                double.IsNaN(arrivalSeconds) || arrivalSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(planStartMs), "대시 타격 예약의 시간 범위를 확인해야 합니다.");
            }

            double travelMs = arrivalSeconds * 1000d;
            if (travelMs >= long.MaxValue)
            {
                return long.MaxValue;
            }

            // 시작 시각을 올릴 때 확보된 소수 밀리초 안에 이동 시간의 소수부가 들어가면 추가 올림이 필요 없습니다.
            decimal roundedStartMs = decimal.Ceiling(planStartMs);
            double availableFractionMs = (double)(roundedStartMs - planStartMs);
            long wholeTravelMs = (long)travelMs;
            if (travelMs - wholeTravelMs > availableFractionMs)
            {
                wholeTravelMs++;
            }

            long arrivalAtMs = AddTime((long)roundedStartMs, wholeTravelMs);
            return Math.Max(arrivalAtMs, Math.Max(nowMs, nextUseAtMs));
        }

        /// <summary>읽기 전용 스킬 검사에 통과한 시각을 한 건 예약합니다.</summary>
        public void Reserve(long atMs)
        {
            if (atMs < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(atMs));
            }

            strikeAtMs = atMs;
        }

        /// <summary>예약 시각과 이전 후딜이 모두 끝났는지 확인합니다.</summary>
        public bool IsStrikeDue(long nowMs)
        {
            return HasReservation && nowMs >= strikeAtMs && nowMs >= RecoveryUntilMs;
        }

        /// <summary>허용된 접근 구간에서 선딜을 시작하고 진행도와 압축 여부를 제공합니다.</summary>
        public bool AdvanceWindup(long nowMs, bool canStart, out float progress, out bool compressed)
        {
            progress = 0f;
            compressed = false;
            if (!HasReservation || nowMs >= strikeAtMs || nowMs < RecoveryUntilMs)
            {
                return false;
            }

            long remainingMs = strikeAtMs - nowMs;
            if (!HasWindup)
            {
                if (!canStart || remainingMs > ContactMs || remainingMs < minimumWindupMs)
                {
                    return false;
                }

                windupStartedAtMs = nowMs;
            }

            long durationMs = strikeAtMs - windupStartedAtMs;
            long elapsedMs = Math.Max(0, nowMs - windupStartedAtMs);
            progress = elapsedMs / (float)durationMs;
            compressed = ContactMs - durationMs >= compressionMs;
            return true;
        }

        /// <summary>실제 스킬 성공 시에만 연계를 진행하고 공통 후딜을 확정합니다.</summary>
        public void ConfirmHit(long nowMs)
        {
            recoveryStart = nowMs;
            RecoveryStage = NextAttack;
            RecoveryUntilMs = AddTime(nowMs, recoveryMs);
            NextAttack = NextAttack == 3 ? 1 : NextAttack + 1;
            Cancel();
        }

        /// <summary>미확정 선딜과 예약만 취소하며 성공한 후딜은 유지합니다.</summary>
        public void Cancel()
        {
            Started = false;
            strikeAtMs = -1;
            windupStartedAtMs = -1;
        }

        /// <summary>새 대여에 대한 연계를 1부터 시작하며 이전 성공의 후딜은 유지합니다.</summary>
        public void ChangeTarget()
        {
            Cancel();
            NextAttack = 1;
        }

        /// <summary>양수 게임 시간 덧셈을 long 상한에서 포화시킵니다.</summary>
        public static long AddTime(long nowMs, long durationMs)
        {
            if (nowMs < 0 || durationMs < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(nowMs));
            }

            return nowMs > long.MaxValue - durationMs ? long.MaxValue : nowMs + durationMs;
        }
    }
}
