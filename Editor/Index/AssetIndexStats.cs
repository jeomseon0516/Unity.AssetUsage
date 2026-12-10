namespace Jeomseon.Unity.AssetUsage.Editor.Index
{
    /// <summary>
    /// 한 질의에서 색인을 계산한 양과 시간입니다.
    /// </summary>
    internal struct AssetIndexStats
    {
        internal int Computed;
        internal int DirtyRefreshed;
        internal long ElapsedMilliseconds;
    }
}
