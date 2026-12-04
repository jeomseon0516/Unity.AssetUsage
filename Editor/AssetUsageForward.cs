using System.Collections.Generic;

namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 대상이 의존하는 에셋 목록입니다. 대상 자신은 포함하지 않습니다.
    /// </summary>
    public sealed class AssetUsageForward
    {
        /// <summary>직접 의존 목록입니다.</summary>
        public IReadOnlyList<AssetUsageEntry> Direct { get; }

        /// <summary>
        /// 재귀 의존 목록(직접 의존 포함)입니다. <see cref="AssetUsageQuery.Recursive"/>가
        /// <see langword="false"/>이면 <see langword="null"/>입니다.
        /// </summary>
        public IReadOnlyList<AssetUsageEntry> Recursive { get; }

        /// <summary>어느 한 목록이라도 <see cref="AssetUsageQuery.Limit"/>에서 잘렸는지 여부입니다.</summary>
        public bool Truncated { get; }

        public AssetUsageForward(IReadOnlyList<AssetUsageEntry> direct, IReadOnlyList<AssetUsageEntry> recursive, bool truncated)
        {
            Direct = direct;
            Recursive = recursive;
            Truncated = truncated;
        }
    }
}
