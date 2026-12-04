using System;

namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 질의에 사용한 메모리 색인의 상태입니다.
    /// </summary>
    public sealed class AssetUsageIndexInfo
    {
        /// <summary>색인을 처음부터 만든 질의입니다.</summary>
        public const string StateColdBuilt = "cold-built";

        /// <summary>변경된 항목만 다시 계산한 질의입니다.</summary>
        public const string StateRefreshed = "refreshed";

        /// <summary>캐시만 사용한 질의입니다.</summary>
        public const string StateWarm = "warm";

        /// <summary><see cref="StateColdBuilt"/>, <see cref="StateRefreshed"/>, <see cref="StateWarm"/> 중 하나입니다.</summary>
        public string State { get; }

        /// <summary>색인을 마지막으로 처음부터 만든 UTC 시각입니다.</summary>
        public DateTime BuiltAtUtc { get; }

        /// <summary>색인에 정방향 항목이 계산된 에셋 수입니다.</summary>
        public int AssetCount { get; }

        /// <summary>이번 질의에서 색인 계산에 쓴 시간(ms)입니다.</summary>
        public long BuildMs { get; }

        /// <summary>이번 질의 전체 시간(ms)입니다.</summary>
        public long QueryMs { get; }

        /// <summary>이번 질의에서 변경으로 다시 계산한 항목 수입니다.</summary>
        public int DirtyEntriesRefreshed { get; }

        public AssetUsageIndexInfo(string state, DateTime builtAtUtc, int assetCount, long buildMs, long queryMs, int dirtyEntriesRefreshed)
        {
            State = state;
            BuiltAtUtc = builtAtUtc;
            AssetCount = assetCount;
            BuildMs = buildMs;
            QueryMs = queryMs;
            DirtyEntriesRefreshed = dirtyEntriesRefreshed;
        }
    }
}
