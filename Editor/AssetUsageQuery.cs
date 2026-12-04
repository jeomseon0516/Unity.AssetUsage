using System.Collections.Generic;

namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// <see cref="AssetUsageFinder.Find"/>에 전달하는 질의입니다.
    /// </summary>
    public sealed class AssetUsageQuery
    {
        /// <summary>역참조 전이 깊이의 최솟값입니다.</summary>
        public const int MinReverseDepth = 1;

        /// <summary>역참조 전이 깊이의 최댓값입니다.</summary>
        public const int MaxReverseDepth = 5;

        /// <summary>목록당 최대 항목 수의 최솟값입니다.</summary>
        public const int MinLimit = 1;

        /// <summary>목록당 최대 항목 수의 최댓값입니다.</summary>
        public const int MaxLimit = 5000;

        /// <summary>
        /// 에셋 경로(<c>Assets/...</c>, <c>Packages/&lt;name&gt;/...</c>) 또는 32자리 16진수 GUID입니다.
        /// </summary>
        public string Target { get; set; }

        /// <summary>질의 방향입니다. 기본값은 <see cref="AssetUsageDirection.Both"/>입니다.</summary>
        public AssetUsageDirection Direction { get; set; } = AssetUsageDirection.Both;

        /// <summary>
        /// 역방향 색인을 만들 루트 목록입니다. <c>Assets</c>, <c>Assets/&lt;sub&gt;</c>,
        /// <c>Packages/&lt;packageName&gt;</c>, <c>ProjectSettings</c>를 허용합니다.
        /// <see langword="null"/>이거나 비어 있으면 <c>Assets</c>를 사용합니다.
        /// </summary>
        public IReadOnlyList<string> Scopes { get; set; }

        /// <summary>정방향 재귀 의존 목록을 함께 반환할지 여부입니다. 기본값은 <see langword="false"/>입니다.</summary>
        public bool Recursive { get; set; }

        /// <summary>역참조 전이 깊이(1~5)입니다. 기본값은 1입니다.</summary>
        public int ReverseDepth { get; set; } = 1;

        /// <summary>목록마다 반환할 최대 항목 수(1~5000)입니다. 기본값은 500입니다.</summary>
        public int Limit { get; set; } = 500;

        /// <summary>역방향 결과 대조 방식입니다. 기본값은 <see cref="AssetUsageCrossCheckMode.None"/>입니다.</summary>
        public AssetUsageCrossCheckMode CrossCheck { get; set; } = AssetUsageCrossCheckMode.None;

        /// <summary>
        /// 질의 전에 메모리 색인을 버리고 다시 만듭니다. 에셋을 다시 import하지 않습니다.
        /// </summary>
        public bool RebuildIndex { get; set; }

        public AssetUsageQuery(string target)
        {
            Target = target;
        }
    }
}
