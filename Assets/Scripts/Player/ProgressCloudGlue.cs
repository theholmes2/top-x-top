using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TopXTop.Difficulty;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;

namespace TopXTop.Player
{
    /// <summary>개발 환경 한 계정의 로그인, 복원 및 변경 묶음 저장을 직렬화합니다.</summary>
    public sealed class ProgressCloudGlue : IDisposable
    {
        const string Project = "d94e2e14-51fb-4b32-bfe3-e9e729530438";
        const string Module = "HunterProgress";
        readonly PlayerGrowthBrick growth;
        readonly WeaponInventoryBrick bag;
        readonly BlacksmithBrick smith;
        readonly GoldWalletBrick wallet;
        readonly LocationBrick location;
        readonly CancellationTokenSource lifetime = new();
        string version, owner;
        bool initialized, dirty, saving, stopped;
        int timer;
        internal string Status { get; private set; }
        internal bool Loading { get; private set; }
        internal event Action Changed;

        /// <summary>현재 전투와 같은 성장, 가방, 위탁 및 지갑 인스턴스를 연결합니다.</summary>
        public ProgressCloudGlue(PlayerGrowthBrick growth, WeaponInventoryBrick bag,
            BlacksmithBrick smith, GoldWalletBrick wallet, LocationBrick location)
        {
            this.growth = growth;
            this.bag = bag;
            this.smith = smith;
            this.wallet = wallet;
            this.location = location;
        }

        internal async void Enter()
        {
            if (Loading || stopped || version != null)
            {
                return;
            }
            Loading = true;
            Status = "진행도 불러오는 중";
            Changed?.Invoke();
            try
            {
                if (Application.cloudProjectId != Project)
                {
                    throw new InvalidOperationException();
                }
                if (!initialized)
                {
                    if (UnityServices.State != ServicesInitializationState.Uninitialized)
                    {
                        throw new InvalidOperationException();
                    }
                    await UnityServices.InitializeAsync(new InitializationOptions()
                        .SetEnvironmentName("development").SetProfile("txtdev"));
                    initialized = true;
                }
                if (stopped)
                {
                    return;
                }
                var auth = AuthenticationService.Instance;
                if (!auth.IsAuthorized)
                {
                    await auth.SignInAnonymouslyAsync();
                }
                if (stopped)
                {
                    return;
                }
                owner = auth.PlayerId;
                CheckOwner();
                string result = await CloudCodeService.Instance.CallModuleEndpointAsync<string>(
                    Module, "Load", new Dictionary<string, object>());
                if (stopped)
                {
                    return;
                }
                CheckOwner();
                if (result == "NEW")
                {
                    version = result;
                }
                else
                {
                    int split = result.IndexOf(':');
                    if (split <= 0)
                    {
                        throw new FormatException();
                    }
                    var state = JsonConvert.DeserializeObject<ProgressSnapshot>(result.Substring(split + 1));
                    growth.Restore(state, bag, wallet);
                    version = result.Substring(0, split);
                }
                growth.Changed += Mark;
                bag.Changed += Mark;
                wallet.Changed += Gold;
                location.Changed += Checkpoint;
                Application.focusChanged += Focus;
                Status = null;
                location.Request(LocationType.Home);
            }
            catch (Exception error)
            {
                Status = "불러오기 실패 · 눌러서 재시도";
                Report(error);
            }
            finally
            {
                Loading = false;
                if (!stopped)
                {
                    Changed?.Invoke();
                }
            }
        }

        void CheckOwner()
        {
            var auth = AuthenticationService.Instance;
            if (!auth.IsAuthorized || string.IsNullOrEmpty(owner) || owner != auth.PlayerId || auth.Profile != "txtdev")
            {
                throw new InvalidOperationException();
            }
        }

        static void Report(Exception error)
        {
            string code = error is RequestFailedException request ? request.ErrorCode.ToString() : "";
            Debug.LogError($"[HunterProgress] {error.GetType().Name} {code}");
        }

        void Gold(long value) => Mark();

        // 첫 변경 이후 최대 10초 단위로 묶고, 이동 완료와 포커스 상실 시 앞당깁니다.
        async void Mark()
        {
            if (stopped || dirty)
            {
                return;
            }
            dirty = true;
            try
            {
                int ticket = ++timer;
                await Task.Delay(10000, lifetime.Token);
                if (ticket == timer)
                {
                    Flush();
                }
            }
            catch (OperationCanceledException)
            {
                // 씬 소유권 종료
            }
        }

        void Focus(bool active)
        {
            if (!active)
            {
                Flush();
            }
        }

        void Checkpoint()
        {
            if (!location.Busy)
            {
                Flush();
            }
        }

        internal async void Flush()
        {
            if (stopped || saving || !dirty || version == null)
            {
                return;
            }
            saving = true;
            dirty = false;
            try
            {
                CheckOwner();
                var data = growth.Capture(wallet.Balance);
                smith.Export(data);
                var arguments = new Dictionary<string, object>
                {
                    ["version"] = version,
                    ["snapshot"] = JsonConvert.SerializeObject(data)
                };
                var next = await CloudCodeService.Instance.CallModuleEndpointAsync<string>(Module, "Save", arguments);
                if (stopped)
                {
                    return;
                }
                CheckOwner();
                if (string.IsNullOrWhiteSpace(next) || next == "CONFLICT")
                {
                    stopped = true;
                    Debug.LogError("[HunterProgress] 저장 충돌로 저장 중단. 재시작하여 최신 데이터를 확인하세요.");
                    return;
                }
                version = next;
            }
            catch (Exception error)
            {
                Report(error);
                dirty = true;
            }
            finally
            {
                saving = false;
                if (dirty && !stopped)
                {
                    dirty = false;
                    Mark();
                }
            }
        }

        /// <summary>세션이 끝나면 예약과 이벤트를 해제하고 늦은 응답을 무시합니다.</summary>
        public void Dispose()
        {
            stopped = true;
            lifetime.Cancel();
            growth.Changed -= Mark;
            bag.Changed -= Mark;
            wallet.Changed -= Gold;
            location.Changed -= Checkpoint;
            Application.focusChanged -= Focus;
            lifetime.Dispose();
        }
    }
}
