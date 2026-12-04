using System;

namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 질의를 처리할 수 없을 때 <see cref="AssetUsageFinder.Find"/>가 던지는 예외입니다.
    /// </summary>
    public sealed class AssetUsageQueryException : Exception
    {
        /// <summary>
        /// <see cref="AssetUsageErrorCode"/>의 오류 코드입니다.
        /// </summary>
        public string Code { get; }

        public AssetUsageQueryException(string code, string message, Exception innerException = null)
            : base(message, innerException)
        {
            Code = code;
        }
    }
}
