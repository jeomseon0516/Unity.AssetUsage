using System.Collections.Generic;

namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 범위 안에서 대상을 참조하는 에셋 목록입니다.
    /// </summary>
    public sealed class AssetUsageReverse
    {
        /// <summary>정규화된 범위 목록입니다.</summary>
        public IReadOnlyList<string> Scopes { get; }

        /// <summary>적용한 전이 깊이입니다.</summary>
        public int Depth { get; }

        /// <summary>
        /// 대상을 참조하는 에셋 목록입니다. <see cref="AssetUsageEntry.Distance"/> 오름차순, 경로 순입니다.
        /// 비어 있어도 "사용되지 않음"을 뜻하지 않습니다. <see cref="AssetUsageResult.UnknownSources"/>를 함께 확인합니다.
        /// </summary>
        public IReadOnlyList<AssetUsageEntry> ReferencedBy { get; }

        /// <summary>목록이 <see cref="AssetUsageQuery.Limit"/>에서 잘렸는지 여부입니다.</summary>
        public bool Truncated { get; }

        public AssetUsageReverse(IReadOnlyList<string> scopes, int depth, IReadOnlyList<AssetUsageEntry> referencedBy, bool truncated)
        {
            Scopes = scopes;
            Depth = depth;
            ReferencedBy = referencedBy;
            Truncated = truncated;
        }
    }
}
