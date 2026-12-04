using UnityEngine;

namespace Jeomseon.Unity.AssetUsage.Tests.Fixtures
{
    /// <summary>
    /// 테스트에서 에셋 간 직렬화 참조를 만들기 위한 ScriptableObject입니다.
    /// </summary>
    public sealed class AssetUsageTestNode : ScriptableObject
    {
        [SerializeField] private Object[] references = System.Array.Empty<Object>();

        public Object[] References
        {
            get => references;
            set => references = value ?? System.Array.Empty<Object>();
        }
    }
}
