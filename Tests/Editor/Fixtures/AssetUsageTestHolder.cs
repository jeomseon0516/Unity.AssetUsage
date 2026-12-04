using UnityEngine;

namespace Jeomseon.Unity.AssetUsage.Tests.Fixtures
{
    /// <summary>
    /// 테스트 Prefab이 에셋을 참조하도록 붙이는 컴포넌트입니다.
    /// </summary>
    public sealed class AssetUsageTestHolder : MonoBehaviour
    {
        [SerializeField] private Object reference;

        public Object Reference
        {
            get => reference;
            set => reference = value;
        }
    }
}
