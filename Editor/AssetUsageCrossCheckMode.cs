namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 역방향 결과를 다른 근거와 대조하는 방식입니다.
    /// </summary>
    public enum AssetUsageCrossCheckMode
    {
        /// <summary>대조하지 않습니다.</summary>
        None,

        /// <summary>
        /// 범위 안 텍스트 직렬화 파일과 <c>.meta</c>에서 대상 GUID 문자열을 찾아 색인 결과와 비교합니다.
        /// 결과가 다르면 경고로만 보고하며 색인 결과가 우선합니다.
        /// </summary>
        TextGuid
    }
}
