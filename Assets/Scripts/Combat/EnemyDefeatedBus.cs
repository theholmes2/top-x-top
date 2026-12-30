using System;
using TopXTop.Enemy;

namespace TopXTop.Combat
{
    /// <summary>현재 전투 Scope에서 확정된 처치를 소비자에게 동기 전달합니다.</summary>
    public sealed class EnemyDefeatedBus : IDisposable
    {
        /// <summary>처치된 적 종류와 설정 경험치·골드를 전달합니다.</summary>
        public event Action<EnemyId, int, int, float, float> Defeated;
        /// <summary>구독자 예외를 보고할 진단 연결입니다.</summary>
        public Action<Exception> ObserverError { private get; set; }

        /// <summary>활성 대여의 처치가 확정됐을 때 한 번 발행합니다.</summary>
        /// <param name = "target">처치된 적의 고정 ID입니다.</param>
        /// <param name = "killXp">처치 경험치입니다.</param>
        /// <param name = "killGold">처치 골드입니다.</param>
        public void Publish(EnemyId target, int killXp, int killGold, float x = 0, float y = 0)
        {
            if (target != EnemyId.None && killXp >= 0 && killGold >= 0)
            {
                if (Defeated == null)
                {
                    return;
                }

                foreach (Action<EnemyId, int, int, float, float> observer in Defeated.GetInvocationList())
                {
                    try
                    {
                        observer(target, killXp, killGold, x, y);
                    }
                    catch (Exception error)
                    {
                        try
                        {
                            if (ObserverError != null)
                            {
                                ObserverError(error);
                            }
                            else
                            {
                                System.Diagnostics.Trace.TraceError(error.ToString());
                            }
                        }
                        catch (Exception diagnosticError)
                        {
                            System.Diagnostics.Trace.TraceError(diagnosticError.ToString());
                        }
                    }
                }
            }
        }

        /// <summary>전투 Scope가 끝날 때 소비자 참조를 해제합니다.</summary>
        public void Dispose()
        {
            Defeated = null;
            ObserverError = null;
        }
    }
}
