using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Jeomseon.Unity.AssetUsage.Tests.Fixtures
{
    /// <summary>
    /// <c>Assets/__AssetUsageTests_&lt;id&gt;</c> 아래에 테스트 에셋을 만들고 정리합니다.
    /// 테스트 전용 코드이므로 AssetDatabase 쓰기 API를 사용합니다.
    /// </summary>
    public sealed class AssetUsageTestFixture : IDisposable
    {
        public string Root { get; }

        public AssetUsageTestFixture()
        {
            var name = "__AssetUsageTests_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            AssetDatabase.CreateFolder("Assets", name);
            Root = "Assets/" + name;
        }

        public string CreateFolder(string relativePath)
        {
            var parent = Root;
            foreach (var segment in relativePath.Split('/'))
            {
                var path = parent + "/" + segment;
                if (!AssetDatabase.IsValidFolder(path))
                {
                    AssetDatabase.CreateFolder(parent, segment);
                }

                parent = path;
            }

            return parent;
        }

        public AssetUsageTestNode CreateNode(string relativePath, params Object[] references)
        {
            var node = ScriptableObject.CreateInstance<AssetUsageTestNode>();
            node.References = references;
            AssetDatabase.CreateAsset(node, PathOf(relativePath + ".asset"));
            AssetDatabase.SaveAssets();
            return node;
        }

        public void SetReferences(AssetUsageTestNode node, params Object[] references)
        {
            node.References = references;
            EditorUtility.SetDirty(node);
            AssetDatabase.SaveAssets();
        }

        public void Delete(Object asset)
        {
            AssetDatabase.DeleteAsset(GetPath(asset));
        }

        public string Move(Object asset, string relativePath)
        {
            var destination = PathOf(relativePath + Path.GetExtension(GetPath(asset)));
            var error = AssetDatabase.MoveAsset(GetPath(asset), destination);
            if (!string.IsNullOrEmpty(error))
            {
                throw new InvalidOperationException(error);
            }

            return destination;
        }

        /// <summary>
        /// 같은 경로를 유지한 채 <c>.meta</c>의 GUID만 새 값으로 바꾸고 다시 import합니다.
        /// 버전 관리 갱신 등으로 에셋이 같은 경로에서 교체되는 경우를 재현합니다.
        /// </summary>
        public string ReplaceGuid(string assetPath)
        {
            var oldGuid = AssetDatabase.AssetPathToGUID(assetPath);
            var newGuid = GUID.Generate().ToString();
            var metaPath = Path.GetFullPath(assetPath + ".meta");
            var meta = File.ReadAllText(metaPath);
            File.WriteAllText(metaPath, meta.Replace("guid: " + oldGuid, "guid: " + newGuid));
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return newGuid;
        }

        public Material CreateMaterial(string relativePath)
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            AssetDatabase.CreateAsset(material, PathOf(relativePath + ".mat"));
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>
        /// <paramref name="material"/>을 참조하는 Prefab을 만듭니다. Editor 어셈블리의 MonoBehaviour는
        /// GameObject에 붙일 수 없으므로 Unity 기본 컴포넌트(MeshRenderer)로 참조를 직렬화합니다.
        /// </summary>
        public GameObject CreatePrefab(string relativePath, Material material)
        {
            var gameObject = new GameObject(Path.GetFileName(relativePath));
            try
            {
                gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
                return PrefabUtility.SaveAsPrefabAsset(gameObject, PathOf(relativePath + ".prefab"));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        public GameObject CreatePrefabVariant(string relativePath, GameObject basePrefab)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            try
            {
                return PrefabUtility.SaveAsPrefabAsset(instance, PathOf(relativePath + ".prefab"));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>
        /// Prefab 인스턴스 하나를 담은 Scene을 저장합니다. 열린 Scene 구성은 가능한 경우 복원합니다.
        /// </summary>
        public string CreateSceneWithPrefab(string relativePath, GameObject prefab)
        {
            var path = PathOf(relativePath + ".unity");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(prefab, scene);
            EditorSceneManager.SaveScene(scene, path);

            if (setup.Length > 0 && setup.All(entry => !string.IsNullOrEmpty(entry.path)))
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
            else
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            return path;
        }

        public string PathOf(string relativePath)
        {
            return Root + "/" + relativePath;
        }

        public static string GetPath(Object asset)
        {
            return AssetDatabase.GetAssetPath(asset);
        }

        /// <summary>
        /// 픽스처 폴더의 모든 파일(<c>.meta</c> 포함) 해시를 경로별로 반환합니다.
        /// </summary>
        public Dictionary<string, string> HashFiles()
        {
            var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
            var physicalRoot = Path.GetFullPath(Root);
            using var sha = SHA256.Create();
            foreach (var file in Directory.GetFiles(physicalRoot, "*", SearchOption.AllDirectories).OrderBy(file => file, StringComparer.Ordinal))
            {
                hashes[file] = Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(file)));
            }

            var rootMeta = physicalRoot + ".meta";
            hashes[rootMeta] = Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(rootMeta)));
            return hashes;
        }

        public void Dispose()
        {
            AssetDatabase.DeleteAsset(Root);
        }
    }
}
