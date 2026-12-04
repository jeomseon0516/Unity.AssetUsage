namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 이 질의가 확인하지 못하는 참조 경로와 그 이유입니다.
    /// </summary>
    public sealed class AssetUsageUnknownSource
    {
        /// <summary>코드가 동적으로 문자열 경로를 로드하는 경우입니다. 항상 포함됩니다.</summary>
        public const string CodeDynamicLoad = "code-dynamic-load";

        /// <summary>Addressables가 설치된 경우입니다.</summary>
        public const string AddressablesKeys = "addressables-keys";

        /// <summary>대상이 스크립트이고 <c>[SerializeReference]</c>로 쓰일 수 있는 경우입니다.</summary>
        public const string SerializeReferenceTypeUsage = "serializereference-type-usage";

        /// <summary>대상이 스크립트이고 코드에서 컴포넌트로 추가될 수 있는 경우입니다.</summary>
        public const string AddComponentByCode = "add-component-by-code";

        /// <summary>범위가 <c>Assets</c> 전체와 <c>ProjectSettings</c>를 모두 포함하지 않는 경우입니다.</summary>
        public const string ScopeExcluded = "scope-excluded";

        /// <summary>AssetBundle 매핑이나 외부 데이터 파일 안의 경로 문자열입니다. 항상 포함됩니다.</summary>
        public const string AssetBundleOrExternalData = "asset-bundle-or-external-data";

        /// <summary>위 상수 중 하나입니다.</summary>
        public string Code { get; }

        /// <summary>사람이 읽을 수 있는 설명입니다.</summary>
        public string Reason { get; }

        public AssetUsageUnknownSource(string code, string reason)
        {
            Code = code;
            Reason = reason;
        }
    }
}
