using Unity.Services.CloudCode.Apis.Extensions;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudSave.Model;

namespace HunterProgress;

/// <summary>개발 계정의 클라이언트 진행도만 Protected 영역에 저장합니다.</summary>
public class Progress
{
    const string Key = "client_progress_v1";
    readonly IGameApiClient api;

    /// <summary>모듈에서 등록한 게임 서비스 클라이언트를 받습니다.</summary>
    public Progress(IGameApiClient api) => this.api = api;

    static string Player(IExecutionContext ctx)
    {
        if (ctx.ProjectId != "d94e2e14-51fb-4b32-bfe3-e9e729530438" ||
            ctx.EnvironmentId != "8c48a030-ea23-4160-9683-1cdf21348dd9" ||
            string.IsNullOrEmpty(ctx.PlayerId))
        {
            throw new InvalidOperationException("development only");
        }
        return ctx.PlayerId;
    }

    /// <summary>최초 생성과 읽기 실패를 구분하고 데이터와 잠금을 함께 반환합니다.</summary>
    [CloudCodeFunction("Load")]
    public async Task<string> Load(IExecutionContext ctx)
    {
        var response = await api.CloudSaveData.GetProtectedItemsAsync(ctx, ctx.ServiceToken,
            ctx.ProjectId, Player(ctx), new() { Key });
        var item = response.Data.Results.SingleOrDefault();
        if (item == null)
        {
            return "NEW";
        }
        return item.WriteLock + ":" + item.Value;
    }

    /// <summary>동일 계정의 이전 잠금과 일치할 때만 전체 스냅샷을 한 건으로 갱신합니다.</summary>
    [CloudCodeFunction("Save")]
    public async Task<string> Save(IExecutionContext ctx, string version, string snapshot)
    {
        var player = Player(ctx);
        using var doc = JsonDocument.Parse(snapshot);
        var root = doc.RootElement;
        if (snapshot.Length > 32000 || root.GetProperty("schema").GetInt32() != 1 ||
            root.GetProperty("gold").GetInt64() < 0 || root.GetProperty("level").GetInt32() < 1 ||
            root.GetProperty("weapons").GetArrayLength() is < 1 or > 44)
        {
            throw new ArgumentException("Invalid snapshot");
        }
        var current = await Load(ctx);
        if (current.Split(':', 2)[0] != version || string.IsNullOrEmpty(version))
        {
            return "CONFLICT";
        }
        var result = await api.CloudSaveData.SetProtectedItemAsync(ctx, ctx.ServiceToken,
            ctx.ProjectId, player, new SetItemBody(Key, snapshot, version == "NEW" ? null! : version));
        return result.Data.WriteLock;
    }
}

/// <summary>인증 컨텍스트를 사용하는 게임 API를 등록합니다.</summary>
public class ModuleSetup : ICloudCodeSetup
{
    /// <summary>모듈 인스턴스가 사용할 서비스입니다.</summary>
    public void Setup(ICloudCodeConfig config) => config.AddGameApiClient();
}
