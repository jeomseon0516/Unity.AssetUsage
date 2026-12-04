namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// <see cref="AssetUsageQueryException.Code"/>에 들어가는 오류 코드입니다.
    /// </summary>
    public static class AssetUsageErrorCode
    {
        /// <summary>대상이 비어 있습니다.</summary>
        public const string TargetRequired = "target_required";

        /// <summary>경로 또는 GUID에 해당하는 에셋이 없습니다.</summary>
        public const string TargetNotFound = "target_not_found";

        /// <summary>대상이 폴더입니다. 폴더 대상은 지원하지 않습니다.</summary>
        public const string TargetIsFolder = "target_is_folder";

        /// <summary>범위 형식이 잘못됐거나 허용되지 않은 위치입니다.</summary>
        public const string InvalidScope = "invalid_scope";

        /// <summary>범위 형식은 올바르지만 해당 폴더나 패키지가 없습니다.</summary>
        public const string ScopeNotFound = "scope_not_found";

        /// <summary>질의 옵션 값이 허용 범위를 벗어났습니다.</summary>
        public const string InvalidParameter = "invalid_parameter";

        /// <summary>Editor가 컴파일 또는 import 중입니다. 완료 후 다시 시도할 수 있습니다.</summary>
        public const string EditorBusy = "editor_busy";

        /// <summary>색인을 만드는 중 예외가 발생했습니다.</summary>
        public const string IndexBuildFailed = "index_build_failed";
    }
}
