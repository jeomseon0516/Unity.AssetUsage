using System.Collections.Generic;

namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// <see cref="AssetUsageFinder.Find"/>의 결과입니다.
    /// </summary>
    public sealed class AssetUsageResult
    {
        /// <summary>결과 스키마 버전입니다.</summary>
        public const int CurrentSchemaVersion = 1;

        /// <summary>참조 단위입니다. 항상 <c>asset-file</c>이며 sub-asset은 구분하지 않습니다.</summary>
        public const string AssetFileGranularity = "asset-file";

        /// <summary>결과 스키마 버전입니다.</summary>
        public int SchemaVersion => CurrentSchemaVersion;

        /// <summary>참조 단위입니다.</summary>
        public string Granularity => AssetFileGranularity;

        /// <summary>질의 대상입니다.</summary>
        public AssetUsageEntry Target { get; }

        /// <summary>대상이 패키지 안에 있는지 여부입니다.</summary>
        public bool TargetIsInPackage { get; }

        /// <summary>정방향 결과입니다. 방향이 <see cref="AssetUsageDirection.Reverse"/>이면 <see langword="null"/>입니다.</summary>
        public AssetUsageForward Forward { get; }

        /// <summary>역방향 결과입니다. 방향이 <see cref="AssetUsageDirection.Forward"/>이면 <see langword="null"/>입니다.</summary>
        public AssetUsageReverse Reverse { get; }

        /// <summary>정적 그래프 밖 사용 신호입니다.</summary>
        public AssetUsageSignals Signals { get; }

        /// <summary>확인하지 못한 참조 경로 목록입니다. 항상 하나 이상 포함됩니다.</summary>
        public IReadOnlyList<AssetUsageUnknownSource> UnknownSources { get; }

        /// <summary>대조 결과입니다. 대조하지 않았으면 <see langword="null"/>입니다.</summary>
        public AssetUsageCrossCheckResult CrossCheck { get; }

        /// <summary>색인 상태입니다.</summary>
        public AssetUsageIndexInfo Index { get; }

        public AssetUsageResult(
            AssetUsageEntry target,
            bool targetIsInPackage,
            AssetUsageForward forward,
            AssetUsageReverse reverse,
            AssetUsageSignals signals,
            IReadOnlyList<AssetUsageUnknownSource> unknownSources,
            AssetUsageCrossCheckResult crossCheck,
            AssetUsageIndexInfo index)
        {
            Target = target;
            TargetIsInPackage = targetIsInPackage;
            Forward = forward;
            Reverse = reverse;
            Signals = signals;
            UnknownSources = unknownSources;
            CrossCheck = crossCheck;
            Index = index;
        }
    }
}
