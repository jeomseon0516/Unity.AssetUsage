namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 정적 참조 그래프 밖에서 대상이 쓰일 수 있음을 알려 주는 신호입니다.
    /// </summary>
    public sealed class AssetUsageSignals
    {
        /// <summary>대상 경로에 <c>Resources</c> 폴더가 포함되는지 여부입니다.</summary>
        public bool InResourcesFolder { get; }

        /// <summary>대상이 Build Profiles/Build Settings의 Scene 목록에 있는지 여부입니다.</summary>
        public bool InBuildSettingsScenes { get; }

        /// <summary>프로젝트에 <c>com.unity.addressables</c>가 설치돼 있는지 여부입니다.</summary>
        public bool AddressablesInstalled { get; }

        /// <summary>대상이 스크립트(<c>MonoScript</c>)인지 여부입니다.</summary>
        public bool IsMonoScript { get; }

        public AssetUsageSignals(bool inResourcesFolder, bool inBuildSettingsScenes, bool addressablesInstalled, bool isMonoScript)
        {
            InResourcesFolder = inResourcesFolder;
            InBuildSettingsScenes = inBuildSettingsScenes;
            AddressablesInstalled = addressablesInstalled;
            IsMonoScript = isMonoScript;
        }
    }
}
