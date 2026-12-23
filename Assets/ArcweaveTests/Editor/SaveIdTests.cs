using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcweave.Tests
{
    ///<summary>Each project asset gets its own save id in the editor, so ArcweavePlayer keeps separate saves per project asset.</summary>
    public class SaveIdTests
    {
        private string temporaryFolder;
        private ArcweaveProjectAsset asset;
        private string assetPath;

        [SetUp]
        public void CreateProjectAsset()
        {
            var folderName = "ArcweaveSaveIdTest_" + Guid.NewGuid().ToString("N");
            temporaryFolder = "Assets/" + folderName;
            AssetDatabase.CreateFolder("Assets", folderName);

            asset = ScriptableObject.CreateInstance<ArcweaveProjectAsset>();
            assetPath = temporaryFolder + "/Project.asset";
            AssetDatabase.CreateAsset(asset, assetPath);
        }

        [TearDown]
        public void DeleteProjectAsset()
        {
            AssetDatabase.DeleteAsset(temporaryFolder);
        }

        [Test]
        public void EmptySaveIdIsSetToTheAssetGuid()
        {
            Assert.That(ArcweaveSaveIds.Assign(asset), Is.True);

            Assert.That(asset.SaveId, Is.EqualTo(AssetDatabase.AssetPathToGUID(assetPath)));
            Assert.That(ArcweaveSaveIds.Assign(asset), Is.False);
        }

        [Test]
        public void DuplicatedAssetGetsItsOwnSaveId()
        {
            ArcweaveSaveIds.Assign(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            var copyPath = temporaryFolder + "/Copy.asset";
            Assert.That(AssetDatabase.CopyAsset(assetPath, copyPath), Is.True);
            var copy = AssetDatabase.LoadAssetAtPath<ArcweaveProjectAsset>(copyPath);
            Assert.That(copy.SaveId, Is.EqualTo(asset.SaveId), "The copy starts with the original's id");

            Assert.That(ArcweaveSaveIds.Assign(copy), Is.True);

            Assert.That(copy.SaveId, Is.EqualTo(AssetDatabase.AssetPathToGUID(copyPath)));
            Assert.That(copy.SaveId, Is.Not.EqualTo(asset.SaveId));
        }

        [Test]
        public void TypedSaveIdIsKeptOnDuplicates()
        {
            // Eg. one asset per language of a project, sharing one save
            asset.SaveId = " my-story ";
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            var copyPath = temporaryFolder + "/Copy.asset";
            AssetDatabase.CopyAsset(assetPath, copyPath);
            var copy = AssetDatabase.LoadAssetAtPath<ArcweaveProjectAsset>(copyPath);

            Assert.That(ArcweaveSaveIds.Assign(asset), Is.False);
            Assert.That(ArcweaveSaveIds.Assign(copy), Is.False);

            Assert.That(asset.SaveId, Is.EqualTo("my-story"), "The id is trimmed");
            Assert.That(copy.SaveId, Is.EqualTo("my-story"));
        }

        [Test]
        public void AssetCreatedFromCodeUsesItsName()
        {
            var created = ScriptableObject.CreateInstance<ArcweaveProjectAsset>();
            try
            {
                created.name = "Episode 1";

                Assert.That(ArcweaveSaveIds.Assign(created), Is.False, "An asset that isn't saved in the project gets no GUID");
                Assert.That(created.SaveId, Is.EqualTo("Episode 1"));
            }
            finally
            {
                Object.DestroyImmediate(created);
            }
        }
    }
}
