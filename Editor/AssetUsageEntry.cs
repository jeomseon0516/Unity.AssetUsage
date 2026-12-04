namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 결과 목록의 에셋 한 건입니다.
    /// </summary>
    public sealed class AssetUsageEntry
    {
        /// <summary>프로젝트 기준 에셋 경로입니다.</summary>
        public string Path { get; }

        /// <summary>에셋 GUID(32자리 16진수)입니다.</summary>
        public string Guid { get; }

        /// <summary>주 에셋 타입의 전체 이름입니다. 알 수 없으면 <see langword="null"/>입니다.</summary>
        public string MainType { get; }

        /// <summary>
        /// 에셋 분류입니다. <c>scene</c>, <c>prefab</c>, <c>prefab-variant</c>, <c>scriptable-object</c>,
        /// <c>material</c>, <c>animator-controller</c>, <c>animation-clip</c>, <c>script</c>,
        /// <c>project-settings</c>, <c>other</c> 중 하나입니다.
        /// </summary>
        public string Kind { get; }

        /// <summary>
        /// 역방향 항목에서 대상까지의 참조 단계 수입니다. 직접 참조는 1입니다. 정방향 항목은 0입니다.
        /// </summary>
        public int Distance { get; }

        public AssetUsageEntry(string path, string guid, string mainType, string kind, int distance)
        {
            Path = path;
            Guid = guid;
            MainType = mainType;
            Kind = kind;
            Distance = distance;
        }
    }
}
