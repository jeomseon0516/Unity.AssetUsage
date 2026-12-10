using System;
using System.Linq;
using Jeomseon.Unity.AssetUsage.Editor;
using Jeomseon.Unity.AssetUsage.Tests.Fixtures;
using NUnit.Framework;
using UnityEditor;

namespace Jeomseon.Unity.AssetUsage.Tests
{
    public sealed class AssetUsageFinderTests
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
        public void Forward_DirectExcludesSelfAndTransitive_RecursiveIncludesTransitive()
        {
            var c = _fixture.CreateNode("C");
            var b = _fixture.CreateNode("B", c);
            var a = _fixture.CreateNode("A", b);

            var result = AssetUsageFinder.Find(new AssetUsageQuery(Path(a))
            {
                Direction = AssetUsageDirection.Forward,
                Recursive = true
            });

            Assert.That(result.Reverse, Is.Null);
            var direct = result.Forward.Direct.Select(entry => entry.Path).ToList();
            Assert.That(direct, Does.Contain(Path(b)));
            Assert.That(direct, Does.Not.Contain(Path(c)));
            Assert.That(direct, Does.Not.Contain(Path(a)));

            var recursive = result.Forward.Recursive.Select(entry => entry.Path).ToList();
            Assert.That(recursive, Does.Contain(Path(b)));
            Assert.That(recursive, Does.Contain(Path(c)));
            Assert.That(recursive, Does.Not.Contain(Path(a)));
            Assert.That(result.Forward.Truncated, Is.False);
        }

        [Test]
        public void Forward_WithoutRecursive_ReturnsNullRecursiveList()
        {
            var c = _fixture.CreateNode("C");
            var b = _fixture.CreateNode("B", c);

            var result = AssetUsageFinder.Find(new AssetUsageQuery(Path(b)) { Direction = AssetUsageDirection.Forward });

            Assert.That(result.Forward.Recursive, Is.Null);
        }

        [Test]
        public void Reverse_DepthOneAndTwo_ReportDistance()
        {
            var c = _fixture.CreateNode("C");
            var b = _fixture.CreateNode("B", c);
            var a = _fixture.CreateNode("A", b);

            var depthOne = FindReverse(Path(c), 1);
            Assert.That(depthOne.Forward, Is.Null);
            Assert.That(depthOne.Reverse.ReferencedBy.Select(entry => entry.Path), Is.EqualTo(new[] { Path(b) }));
            Assert.That(depthOne.Reverse.ReferencedBy[0].Distance, Is.EqualTo(1));
            Assert.That(depthOne.Reverse.ReferencedBy[0].Kind, Is.EqualTo("scriptable-object"));

            var depthTwo = FindReverse(Path(c), 2);
            var entries = depthTwo.Reverse.ReferencedBy;
            Assert.That(entries.Select(entry => entry.Path), Is.EqualTo(new[] { Path(b), Path(a) }));
            Assert.That(entries.Select(entry => entry.Distance), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(depthTwo.Reverse.Depth, Is.EqualTo(2));
        }

        [Test]
        public void Reverse_Cycle_TerminatesAndListsEachAssetOnce()
        {
            var a = _fixture.CreateNode("A");
            var b = _fixture.CreateNode("B", a);
            _fixture.SetReferences(a, b);

            var result = FindReverse(Path(a), AssetUsageQuery.MaxReverseDepth);

            Assert.That(result.Reverse.ReferencedBy.Select(entry => entry.Path), Is.EqualTo(new[] { Path(b) }));
        }

        [Test]
        public void Reverse_PrefabSceneAndVariant_AreListedWithKinds()
        {
            var c = _fixture.CreateMaterial("C");
            var prefab = _fixture.CreatePrefab("Prefab_A", c);
            var variant = _fixture.CreatePrefabVariant("Prefab_A_Variant", prefab);
            var scenePath = _fixture.CreateSceneWithPrefab("Scene_A", prefab);

            var ofNode = FindReverse(Path(c), 1);
            Assert.That(ofNode.Reverse.ReferencedBy.Select(entry => entry.Path), Does.Contain(Path(prefab)));
            Assert.That(ofNode.Reverse.ReferencedBy.Single(entry => entry.Path == Path(prefab)).Kind, Is.EqualTo("prefab"));

            var ofPrefab = FindReverse(Path(prefab), 1);
            var referrers = ofPrefab.Reverse.ReferencedBy;
            Assert.That(referrers.Select(entry => entry.Path), Does.Contain(Path(variant)));
            Assert.That(referrers.Select(entry => entry.Path), Does.Contain(scenePath));
            Assert.That(referrers.Single(entry => entry.Path == Path(variant)).Kind, Is.EqualTo("prefab-variant"));
            Assert.That(referrers.Single(entry => entry.Path == scenePath).Kind, Is.EqualTo("scene"));
        }

        [Test]
        public void Reverse_RepeatedQuery_KeepsCachedPrefabKinds()
        {
            var prefab = _fixture.CreatePrefab("Prefab_A", _fixture.CreateMaterial("C"));
            var variant = _fixture.CreatePrefabVariant("Prefab_A_Variant", prefab);

            var first = FindReverse(Path(prefab), 1);
            var second = FindReverse(Path(prefab), 1);

            Assert.That(first.Reverse.ReferencedBy.Single(entry => entry.Path == Path(variant)).Kind, Is.EqualTo("prefab-variant"));
            Assert.That(second.Reverse.ReferencedBy.Single(entry => entry.Path == Path(variant)).Kind, Is.EqualTo("prefab-variant"));
            Assert.That(second.Target.Kind, Is.EqualTo("prefab"));
        }

        [Test]
        public void Scope_NarrowedToSubFolder_ExcludesOutsideReferrersAndReportsScopeExcluded()
        {
            var subFolder = _fixture.CreateFolder("Sub");
            var c = _fixture.CreateNode("Sub/C");
            var inside = _fixture.CreateNode("Sub/Inside", c);
            var outside = _fixture.CreateNode("Outside", c);

            var narrow = AssetUsageFinder.Find(new AssetUsageQuery(Path(c))
            {
                Direction = AssetUsageDirection.Reverse,
                Scopes = new[] { subFolder }
            });

            var narrowPaths = narrow.Reverse.ReferencedBy.Select(entry => entry.Path).ToList();
            Assert.That(narrowPaths, Does.Contain(Path(inside)));
            Assert.That(narrowPaths, Does.Not.Contain(Path(outside)));
            Assert.That(Codes(narrow), Does.Contain(AssetUsageUnknownSource.ScopeExcluded));

            var wide = FindReverse(Path(c), 1);
            Assert.That(wide.Reverse.ReferencedBy.Select(entry => entry.Path), Does.Contain(Path(outside)));
        }

        [Test]
        public void Scope_OverlappingEntries_AreDeduplicated()
        {
            var subFolder = _fixture.CreateFolder("Sub");
            var c = _fixture.CreateNode("C");

            var result = AssetUsageFinder.Find(new AssetUsageQuery(Path(c))
            {
                Direction = AssetUsageDirection.Reverse,
                Scopes = new[] { subFolder, _fixture.Root, _fixture.Root + "/" }
            });

            Assert.That(result.Reverse.Scopes, Is.EqualTo(new[] { _fixture.Root }));
        }

        [TestCase("../Assets")]
        [TestCase("Assets/../Library")]
        [TestCase("/Assets")]
        [TestCase("C:/Project/Assets")]
        [TestCase("Library")]
        [TestCase("Library/ScriptAssemblies")]
        [TestCase("Packages")]
        [TestCase("ProjectSettings/GraphicsSettings.asset")]
        [TestCase("")]
        public void Scope_InvalidValues_AreRejected(string scope)
        {
            var c = _fixture.CreateNode("C");

            AssertError(new AssetUsageQuery(Path(c)) { Scopes = new[] { scope } }, AssetUsageErrorCode.InvalidScope);
        }

        [TestCase("Assets/__AssetUsage_NoSuchFolder")]
        [TestCase("Packages/com.jeomseon.no-such-package")]
        public void Scope_MissingFolderOrPackage_ReportsScopeNotFound(string scope)
        {
            var c = _fixture.CreateNode("C");

            AssertError(new AssetUsageQuery(Path(c)) { Scopes = new[] { scope } }, AssetUsageErrorCode.ScopeNotFound);
        }

        [Test]
        public void Target_GuidAndPath_ResolveToSameAsset()
        {
            var c = _fixture.CreateNode("C");
            var guid = AssetDatabase.AssetPathToGUID(Path(c));

            var byGuid = AssetUsageFinder.Find(new AssetUsageQuery(guid.ToUpperInvariant()) { Direction = AssetUsageDirection.Forward });
            var byPath = AssetUsageFinder.Find(new AssetUsageQuery(Path(c).Replace('/', '\\')) { Direction = AssetUsageDirection.Forward });

            Assert.That(byGuid.Target.Path, Is.EqualTo(Path(c)));
            Assert.That(byGuid.Target.Guid, Is.EqualTo(guid));
            Assert.That(byPath.Target.Guid, Is.EqualTo(guid));
            Assert.That(byPath.TargetIsInPackage, Is.False);
        }

        [Test]
        public void Target_CaseVariantPath_ReturnsCanonicalPath()
        {
            var c = _fixture.CreateNode("CaseTarget");
            var canonical = Path(c);
            var variant = canonical.Substring(0, canonical.Length - "CaseTarget.asset".Length) + "casetarget.ASSET";

            var result = AssetUsageFinder.Find(new AssetUsageQuery(variant) { Direction = AssetUsageDirection.Forward });

            Assert.That(result.Target.Path, Is.EqualTo(canonical));
            Assert.That(result.Target.Guid, Is.EqualTo(AssetDatabase.AssetPathToGUID(canonical)));
        }

        [Test]
        public void Target_InvalidValues_ReportErrorCodes()
        {
            AssertError(new AssetUsageQuery(null), AssetUsageErrorCode.TargetRequired);
            AssertError(new AssetUsageQuery("  "), AssetUsageErrorCode.TargetRequired);
            AssertError(new AssetUsageQuery(_fixture.Root), AssetUsageErrorCode.TargetIsFolder);
            AssertError(new AssetUsageQuery(_fixture.PathOf("Missing.asset")), AssetUsageErrorCode.TargetNotFound);
            AssertError(new AssetUsageQuery(new string('0', 31) + "1"), AssetUsageErrorCode.TargetNotFound);
            AssertError(new AssetUsageQuery("Assets/../ProjectSettings/TagManager.asset"), AssetUsageErrorCode.TargetNotFound);
            AssertError(new AssetUsageQuery("C:/Temp/file.asset"), AssetUsageErrorCode.TargetNotFound);
        }

        [Test]
        public void Options_OutOfRange_ReportInvalidParameter()
        {
            var c = _fixture.CreateNode("C");

            AssertError(new AssetUsageQuery(Path(c)) { ReverseDepth = 0 }, AssetUsageErrorCode.InvalidParameter);
            AssertError(new AssetUsageQuery(Path(c)) { ReverseDepth = AssetUsageQuery.MaxReverseDepth + 1 }, AssetUsageErrorCode.InvalidParameter);
            AssertError(new AssetUsageQuery(Path(c)) { Limit = 0 }, AssetUsageErrorCode.InvalidParameter);
            AssertError(new AssetUsageQuery(Path(c)) { Limit = AssetUsageQuery.MaxLimit + 1 }, AssetUsageErrorCode.InvalidParameter);
            AssertError(new AssetUsageQuery(Path(c)) { Direction = (AssetUsageDirection)42 }, AssetUsageErrorCode.InvalidParameter);
        }

        [Test]
        public void Limit_TruncatesReverseList()
        {
            var c = _fixture.CreateNode("C");
            _fixture.CreateNode("R1", c);
            _fixture.CreateNode("R2", c);
            _fixture.CreateNode("R3", c);

            var result = AssetUsageFinder.Find(new AssetUsageQuery(Path(c))
            {
                Direction = AssetUsageDirection.Reverse,
                Scopes = new[] { _fixture.Root },
                Limit = 2
            });

            Assert.That(result.Reverse.ReferencedBy.Count, Is.EqualTo(2));
            Assert.That(result.Reverse.Truncated, Is.True);
        }

        [Test]
        public void Index_ColdThenWarm_ReportsState()
        {
            var c = _fixture.CreateNode("C");
            _fixture.CreateNode("B", c);

            var first = FindReverse(Path(c), 1);
            var second = FindReverse(Path(c), 1);

            Assert.That(first.Index.State, Is.EqualTo(AssetUsageIndexInfo.StateColdBuilt));
            Assert.That(first.Index.AssetCount, Is.GreaterThan(0));
            Assert.That(second.Index.State, Is.EqualTo(AssetUsageIndexInfo.StateWarm));
            Assert.That(second.Index.DirtyEntriesRefreshed, Is.Zero);
        }

        [Test]
        public void Index_ChangedReference_RefreshesOnlyDirtyEntry()
        {
            var c = _fixture.CreateNode("C");
            var b = _fixture.CreateNode("B", c);
            var unrelated = _fixture.CreateNode("Unrelated");

            var before = FindReverse(Path(c), 1);
            Assert.That(before.Reverse.ReferencedBy.Select(entry => entry.Path), Does.Contain(Path(b)));

            _fixture.SetReferences(b, unrelated);
            var after = FindReverse(Path(c), 1);

            Assert.That(after.Reverse.ReferencedBy.Select(entry => entry.Path), Does.Not.Contain(Path(b)));
            Assert.That(after.Index.DirtyEntriesRefreshed, Is.GreaterThanOrEqualTo(1));
            Assert.That(after.Index.State, Is.EqualTo(AssetUsageIndexInfo.StateRefreshed));
        }

        [Test]
        public void Index_DeletedAsset_IsRemovedFromCachedCount()
        {
            var target = _fixture.CreateNode("Target");
            var referrer = _fixture.CreateNode("Referrer", target);

            var before = FindReverse(Path(target), 1);
            Assert.That(before.Reverse.ReferencedBy.Select(entry => entry.Path), Does.Contain(Path(referrer)));

            _fixture.Delete(referrer);
            var after = FindReverse(Path(target), 1);

            Assert.That(after.Reverse.ReferencedBy, Is.Empty);
            Assert.That(after.Index.AssetCount, Is.EqualTo(before.Index.AssetCount - 1));
        }

        [Test]
        public void Index_MovedAsset_ReusesGuidAndRefreshesItsPath()
        {
            var target = _fixture.CreateNode("Target");
            var referrer = _fixture.CreateNode("Referrer", target);
            var guid = AssetDatabase.AssetPathToGUID(Path(referrer));

            var before = FindReverse(Path(target), 1);
            var movedPath = _fixture.Move(referrer, "MovedReferrer");
            var after = FindReverse(Path(target), 1);

            Assert.That(AssetDatabase.AssetPathToGUID(movedPath), Is.EqualTo(guid));
            Assert.That(after.Reverse.ReferencedBy.Select(entry => entry.Path), Is.EqualTo(new[] { movedPath }));
            Assert.That(after.Index.AssetCount, Is.EqualTo(before.Index.AssetCount));
            Assert.That(after.Index.DirtyEntriesRefreshed, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Index_SamePathGuidReplacement_DropsOrphanedEntry()
        {
            var target = _fixture.CreateNode("Target");
            var referrer = _fixture.CreateNode("Referrer", target);
            var referrerPath = Path(referrer);
            var oldGuid = AssetDatabase.AssetPathToGUID(referrerPath);

            var before = FindReverse(Path(target), 1);
            var newGuid = _fixture.ReplaceGuid(referrerPath);
            var after = FindReverse(Path(target), 1);

            Assert.That(AssetDatabase.AssetPathToGUID(referrerPath), Is.EqualTo(newGuid));
            Assert.That(newGuid, Is.Not.EqualTo(oldGuid));
            Assert.That(after.Reverse.ReferencedBy.Select(entry => entry.Guid), Is.EqualTo(new[] { newGuid }));
            Assert.That(after.Index.AssetCount, Is.EqualTo(before.Index.AssetCount));
        }

        [Test]
        public void RebuildIndex_StartsFromCold()
        {
            var c = _fixture.CreateNode("C");
            FindReverse(Path(c), 1);

            var rebuilt = AssetUsageFinder.Find(new AssetUsageQuery(Path(c))
            {
                Direction = AssetUsageDirection.Reverse,
                Scopes = new[] { _fixture.Root },
                RebuildIndex = true
            });

            Assert.That(rebuilt.Index.State, Is.EqualTo(AssetUsageIndexInfo.StateColdBuilt));
        }

        [Test]
        public void UnknownSources_AlwaysIncludeDynamicLoadAndExternalData()
        {
            var c = _fixture.CreateNode("C");

            var result = FindReverse(Path(c), 1);

            Assert.That(result.Reverse.ReferencedBy, Is.Empty);
            Assert.That(Codes(result), Does.Contain(AssetUsageUnknownSource.CodeDynamicLoad));
            Assert.That(Codes(result), Does.Contain(AssetUsageUnknownSource.AssetBundleOrExternalData));
            Assert.That(result.SchemaVersion, Is.EqualTo(1));
            Assert.That(result.Granularity, Is.EqualTo("asset-file"));
            Assert.That(Codes(result).Contains(AssetUsageUnknownSource.AddressablesKeys), Is.EqualTo(result.Signals.AddressablesInstalled));
        }

        [Test]
        public void MonoScriptTarget_ReportsScriptSignalsAndReferrers()
        {
            var node = _fixture.CreateNode("Node");
            var scriptPath = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(node));

            var result = FindReverse(scriptPath, 1);

            Assert.That(result.Signals.IsMonoScript, Is.True);
            Assert.That(result.Target.Kind, Is.EqualTo("script"));
            Assert.That(result.TargetIsInPackage, Is.EqualTo(scriptPath.StartsWith("Packages/", StringComparison.Ordinal)));
            Assert.That(Codes(result), Does.Contain(AssetUsageUnknownSource.SerializeReferenceTypeUsage));
            Assert.That(Codes(result), Does.Contain(AssetUsageUnknownSource.AddComponentByCode));
            Assert.That(result.Reverse.ReferencedBy.Select(entry => entry.Path), Does.Contain(Path(node)));
        }

        [Test]
        public void ResourcesFolderTarget_SetsSignal()
        {
            _fixture.CreateFolder("Resources");
            var inResources = _fixture.CreateNode("Resources/Res_A");
            var outside = _fixture.CreateNode("Plain");

            Assert.That(FindReverse(Path(inResources), 1).Signals.InResourcesFolder, Is.True);
            Assert.That(FindReverse(Path(outside), 1).Signals.InResourcesFolder, Is.False);
        }

        [Test]
        public void CrossCheck_TextGuid_AgreesWithIndexForTextAssets()
        {
            var c = _fixture.CreateNode("C");
            var b = _fixture.CreateNode("B", c);

            var result = AssetUsageFinder.Find(new AssetUsageQuery(Path(c))
            {
                Direction = AssetUsageDirection.Reverse,
                Scopes = new[] { _fixture.Root },
                CrossCheck = AssetUsageCrossCheckMode.TextGuid
            });

            Assert.That(result.CrossCheck, Is.Not.Null);
            Assert.That(result.CrossCheck.Mode, Is.EqualTo("text-guid"));
            Assert.That(result.CrossCheck.TextOnly, Is.Empty);
            Assert.That(result.CrossCheck.IndexOnly, Is.Empty);
            Assert.That(result.CrossCheck.FilesScanned, Is.GreaterThan(0));
            Assert.That(result.Reverse.ReferencedBy.Select(entry => entry.Path), Does.Contain(Path(b)));
        }

        [Test]
        public void Find_DoesNotModifyFixtureFiles()
        {
            var c = _fixture.CreateNode("C");
            var b = _fixture.CreateNode("B", c);
            _fixture.CreatePrefab("Prefab_A", _fixture.CreateMaterial("M"));
            var before = _fixture.HashFiles();

            AssetUsageFinder.Find(new AssetUsageQuery(Path(c))
            {
                Direction = AssetUsageDirection.Both,
                Recursive = true,
                ReverseDepth = AssetUsageQuery.MaxReverseDepth,
                Scopes = new[] { _fixture.Root },
                CrossCheck = AssetUsageCrossCheckMode.TextGuid,
                RebuildIndex = true
            });

            Assert.That(_fixture.HashFiles(), Is.EqualTo(before));
        }

        private AssetUsageResult FindReverse(string target, int depth)
        {
            return AssetUsageFinder.Find(new AssetUsageQuery(target)
            {
                Direction = AssetUsageDirection.Reverse,
                Scopes = new[] { _fixture.Root },
                ReverseDepth = depth
            });
        }

        private static string Path(UnityEngine.Object asset)
        {
            return AssetUsageTestFixture.GetPath(asset);
        }

        private static string[] Codes(AssetUsageResult result)
        {
            return result.UnknownSources.Select(source => source.Code).ToArray();
        }

        private static void AssertError(AssetUsageQuery query, string expectedCode)
        {
            var exception = Assert.Throws<AssetUsageQueryException>(() => AssetUsageFinder.Find(query));
            Assert.That(exception.Code, Is.EqualTo(expectedCode), exception.Message);
        }
    }
}
