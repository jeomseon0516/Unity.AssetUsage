using System.Linq;
using Jeomseon.Unity.AssetUsage.Editor;
using Jeomseon.Unity.AssetUsage.Editor.Mcp;
using Jeomseon.Unity.AssetUsage.Tests.Fixtures;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Services;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Jeomseon.Unity.AssetUsage.Tests.Mcp
{
    public sealed class FindAssetReferencesToolTests
    {
        private AssetUsageTestFixture _fixture;

        [SetUp]
        public void SetUp()
        {
            AssetUsageFinder.InvalidateIndex();
            _fixture = new AssetUsageTestFixture();
        }

        [TearDown]
        public void TearDown()
        {
            _fixture?.Dispose();
            _fixture = null;
            AssetUsageFinder.InvalidateIndex();
        }

        [Test]
        public void Discovery_ExposesToolAndParameterSchema()
        {
            var metadata = MCPServiceLocator.ToolDiscovery.GetToolMetadata(FindAssetReferencesTool.ToolName);

            Assert.That(metadata, Is.Not.Null);
            Assert.That(metadata.Group, Is.EqualTo("core"));
            Assert.That(metadata.Description, Does.StartWith("Read-only."));

            var parameters = metadata.Parameters.ToDictionary(parameter => parameter.Name);
            Assert.That(parameters.Keys, Is.EquivalentTo(new[]
            {
                "target", "direction", "scopes", "recursive", "reverseDepth", "limit", "crossCheck", "rebuildIndex"
            }));
            Assert.That(parameters["target"].Required, Is.True);
            Assert.That(parameters["target"].Type, Is.EqualTo("string"));
            Assert.That(parameters["scopes"].Type, Is.EqualTo("array"));
            Assert.That(parameters["reverseDepth"].Type, Is.EqualTo("integer"));
            Assert.That(parameters["recursive"].Type, Is.EqualTo("boolean"));
            Assert.That(parameters["direction"].Required, Is.False);
        }

        [Test]
        public void HandleCommand_MissingTarget_ReturnsErrorCode()
        {
            var response = FindAssetReferencesTool.HandleCommand(new JObject());

            var error = AsError(response);
            Assert.That(error.Code, Is.EqualTo(AssetUsageErrorCode.TargetRequired));
            Assert.That(((JObject)error.Data)["retryable"].Value<bool>(), Is.False);
        }

        [Test]
        public void HandleCommand_NullParams_ReturnsTargetRequired()
        {
            var error = AsError(FindAssetReferencesTool.HandleCommand(null));

            Assert.That(error.Code, Is.EqualTo(AssetUsageErrorCode.TargetRequired));
        }

        [TestCase("direction", "sideways")]
        [TestCase("crossCheck", "unity-search")]
        [TestCase("limit", "many")]
        [TestCase("recursive", "maybe")]
        public void HandleCommand_InvalidOption_ReturnsInvalidParameter(string name, string value)
        {
            var c = _fixture.CreateNode("C");

            var error = AsError(FindAssetReferencesTool.HandleCommand(new JObject
            {
                ["target"] = AssetUsageTestFixture.GetPath(c),
                [name] = value
            }));

            Assert.That(error.Code, Is.EqualTo(AssetUsageErrorCode.InvalidParameter));
        }

        [Test]
        public void HandleCommand_MalformedScopesJson_ReturnsInvalidParameter()
        {
            var c = _fixture.CreateNode("C");

            var error = AsError(FindAssetReferencesTool.HandleCommand(new JObject
            {
                ["target"] = AssetUsageTestFixture.GetPath(c),
                ["scopes"] = "[Assets"
            }));

            Assert.That(error.Code, Is.EqualTo(AssetUsageErrorCode.InvalidParameter));
        }

        [TestCase("limit")]
        [TestCase("reverseDepth")]
        public void HandleCommand_IntegerOutOfIntRange_ReturnsInvalidParameter(string name)
        {
            var c = _fixture.CreateNode("C");

            var error = AsError(FindAssetReferencesTool.HandleCommand(new JObject
            {
                ["target"] = AssetUsageTestFixture.GetPath(c),
                [name] = 3000000000L
            }));

            Assert.That(error.Code, Is.EqualTo(AssetUsageErrorCode.InvalidParameter));
        }

        [Test]
        public void HandleCommand_InvalidScope_ReturnsInvalidScope()
        {
            var c = _fixture.CreateNode("C");

            var error = AsError(FindAssetReferencesTool.HandleCommand(new JObject
            {
                ["target"] = AssetUsageTestFixture.GetPath(c),
                ["scopes"] = new JArray("../outside")
            }));

            Assert.That(error.Code, Is.EqualTo(AssetUsageErrorCode.InvalidScope));
        }

        [Test]
        public void HandleCommand_Reverse_ReturnsSchemaVersionOneData()
        {
            var c = _fixture.CreateNode("C");
            var b = _fixture.CreateNode("B", c);

            var data = AsSuccessData(FindAssetReferencesTool.HandleCommand(new JObject
            {
                ["target"] = AssetUsageTestFixture.GetPath(c),
                ["direction"] = "reverse",
                ["scopes"] = new JArray(_fixture.Root)
            }));

            Assert.That(data["schemaVersion"].Value<int>(), Is.EqualTo(1));
            Assert.That(data["granularity"].Value<string>(), Is.EqualTo("asset-file"));
            Assert.That(data["target"]["path"].Value<string>(), Is.EqualTo(AssetUsageTestFixture.GetPath(c)));
            Assert.That(data["target"]["isInPackage"].Value<bool>(), Is.False);
            Assert.That(data["forward"].Type, Is.EqualTo(JTokenType.Null));

            var referrers = (JArray)data["reverse"]["referencedBy"];
            Assert.That(referrers.Count, Is.EqualTo(1));
            Assert.That(referrers[0]["path"].Value<string>(), Is.EqualTo(AssetUsageTestFixture.GetPath(b)));
            Assert.That(referrers[0]["distance"].Value<int>(), Is.EqualTo(1));

            var codes = ((JArray)data["unknownSources"]).Select(source => source["code"].Value<string>()).ToArray();
            Assert.That(codes, Does.Contain("code-dynamic-load"));
            Assert.That(data["index"]["state"].Value<string>(), Is.EqualTo("cold-built"));
            Assert.That(data["context"]["unityVersion"].Value<string>(), Is.Not.Empty);
        }

        [Test]
        public void HandleCommand_AcceptsSnakeCaseAndStringEncodedScopes()
        {
            var c = _fixture.CreateNode("C");
            var b = _fixture.CreateNode("B", c);
            _fixture.CreateNode("A", b);

            var data = AsSuccessData(FindAssetReferencesTool.HandleCommand(new JObject
            {
                ["target"] = AssetUsageTestFixture.GetPath(c),
                ["direction"] = "reverse",
                ["scopes"] = "[\"" + _fixture.Root + "\"]",
                ["reverse_depth"] = 2,
                ["cross_check"] = "text-guid"
            }));

            Assert.That(data["reverse"]["depth"].Value<int>(), Is.EqualTo(2));
            Assert.That(((JArray)data["reverse"]["referencedBy"]).Count, Is.EqualTo(2));
            Assert.That(data["crossCheck"]["mode"].Value<string>(), Is.EqualTo("text-guid"));
        }

        private static ErrorResponse AsError(object response)
        {
            Assert.That(response, Is.InstanceOf<ErrorResponse>());
            return (ErrorResponse)response;
        }

        private static JObject AsSuccessData(object response)
        {
            Assert.That(response, Is.InstanceOf<SuccessResponse>(), () => (response as ErrorResponse)?.Error);
            return (JObject)((SuccessResponse)response).Data;
        }
    }
}
