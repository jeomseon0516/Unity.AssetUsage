namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 질의할 참조 방향입니다.
    /// </summary>
    public enum AssetUsageDirection
    {
        /// <summary>대상이 의존하는 에셋(정방향)만 반환합니다.</summary>
        Forward,

        /// <summary>범위 안에서 대상을 참조하는 에셋(역방향)만 반환합니다.</summary>
        Reverse,

        /// <summary>정방향과 역방향을 모두 반환합니다.</summary>
        Both
    }
}
