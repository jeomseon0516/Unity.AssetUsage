using System.Collections.Generic;

namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// <see cref="AssetUsageCrossCheckMode.TextGuid"/> 대조 결과입니다. 직접 참조(거리 1)만 비교합니다.
    /// </summary>
    public sealed class AssetUsageCrossCheckResult
    {
        /// <summary>대조 방식 이름(<c>text-guid</c>)입니다.</summary>
        public string Mode { get; }

        /// <summary>텍스트에서는 GUID가 보였지만 색인 직접 참조에는 없는 에셋 경로입니다.</summary>
        public IReadOnlyList<string> TextOnly { get; }

        /// <summary>색인 직접 참조에는 있지만 텍스트에서는 GUID가 보이지 않은 에셋 경로입니다.</summary>
        public IReadOnlyList<string> IndexOnly { get; }

        /// <summary>텍스트로 읽을 수 없어 건너뛴 직렬화 파일 수입니다.</summary>
        public int BinarySkipped { get; }

        /// <summary>읽은 텍스트 파일 수입니다.</summary>
        public int FilesScanned { get; }

        public AssetUsageCrossCheckResult(string mode, IReadOnlyList<string> textOnly, IReadOnlyList<string> indexOnly, int binarySkipped, int filesScanned)
        {
            Mode = mode;
            TextOnly = textOnly;
            IndexOnly = indexOnly;
            BinarySkipped = binarySkipped;
            FilesScanned = filesScanned;
        }
    }
}
