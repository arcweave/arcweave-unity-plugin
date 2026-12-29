using System;
using System.IO;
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
        public void PastedIdOfAnotherAssetIsKept()
        {
            // Eg. Story_EN shipped with its generated id, and Story_FR shares its save
            ArcweaveSaveIds.Assign(asset);
            var other = CreateAsset("Other.asset");
            ArcweaveSaveIds.Assign(other);

            other.SaveId = asset.SaveId;

            Assert.That(ArcweaveSaveIds.Assign(other), Is.False);
            ArcweaveSaveIds.AssignAll(temporaryFolder);
            Assert.That(other.SaveId, Is.EqualTo(AssetDatabase.AssetPathToGUID(assetPath)));
            Assert.That(asset.SaveId, Is.EqualTo(AssetDatabase.AssetPathToGUID(assetPath)));
        }

        [Test]
        public void ClearedIdIsSetToTheAssetGuidAgain()
        {
            asset.SaveId = "my-story";

            asset.SaveId = " ";

            Assert.That(ArcweaveSaveIds.Assign(asset), Is.True);
            Assert.That(asset.SaveId, Is.EqualTo(AssetDatabase.AssetPathToGUID(assetPath)));
        }

        [Test]
        public void DuplicateOfDeletedAssetKeepsItsSaveId()
        {
            ArcweaveSaveIds.Assign(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            var originalId = asset.SaveId;
            var copyPath = temporaryFolder + "/Copy.asset";
            AssetDatabase.CopyAsset(assetPath, copyPath);
            AssetDatabase.DeleteAsset(assetPath);
            var copy = AssetDatabase.LoadAssetAtPath<ArcweaveProjectAsset>(copyPath);

            Assert.That(ArcweaveSaveIds.Assign(copy), Is.True, "The copy takes over the id");

            Assert.That(copy.SaveId, Is.EqualTo(originalId), "Nothing else uses the id, so the saves made with it still load");
            var secondCopyPath = temporaryFolder + "/SecondCopy.asset";
            AssetDatabase.SaveAssetIfDirty(copy);
            AssetDatabase.CopyAsset(copyPath, secondCopyPath);
            var secondCopy = AssetDatabase.LoadAssetAtPath<ArcweaveProjectAsset>(secondCopyPath);
            Assert.That(ArcweaveSaveIds.Assign(secondCopy), Is.True);
            Assert.That(secondCopy.SaveId, Is.EqualTo(AssetDatabase.AssetPathToGUID(secondCopyPath)), "A copy of it gets its own id");
        }

        [Test]
        public void AssignAllGivesEveryAssetItsOwnSaveIdAndSavesIt()
        {
            ArcweaveSaveIds.Assign(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            var copyPath = temporaryFolder + "/Copy.asset";
            AssetDatabase.CopyAsset(assetPath, copyPath);
            var copy = AssetDatabase.LoadAssetAtPath<ArcweaveProjectAsset>(copyPath);

            ArcweaveSaveIds.AssignAll(temporaryFolder);

            Assert.That(asset.SaveId, Is.EqualTo(AssetDatabase.AssetPathToGUID(assetPath)));
            Assert.That(copy.SaveId, Is.EqualTo(AssetDatabase.AssetPathToGUID(copyPath)));
            Assert.That(EditorUtility.IsDirty(copy), Is.False, "The changed asset is saved");
        }

        [Test]
        public void GeneratedIdThatWasNotSavedIsSaved()
        {
            // The inspector sets the id without saving the asset, so it is already set when a build starts
            ArcweaveSaveIds.Assign(asset);

            Assert.That(ArcweaveSaveIds.AssignAndSave(asset), Is.False, "The id was already set");

            AssertIsSavedWithId(AssetDatabase.AssetPathToGUID(assetPath));
        }

        [Test]
        public void TypedIdThatWasNotSavedIsSaved()
        {
            asset.SaveId = "my-story";
            EditorUtility.SetDirty(asset);

            Assert.That(ArcweaveSaveIds.AssignAndSave(asset), Is.False, "A typed id is kept");

            AssertIsSavedWithId("my-story");
        }

        [Test]
        public void AssignAndSaveIgnoresAMissingAsset()
        {
            Assert.That(ArcweaveSaveIds.AssignAndSave(null), Is.False);
        }

        [TestCase("Assets/Project.asset", true)]
        [TestCase("Packages/com.example.story/Project.asset", false)]
        [TestCase("AssetsOfAPackage/Project.asset", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void IdsAreOnlySetUnderAssets(string path, bool expected)
        {
            Assert.That(ArcweaveSaveIds.CanSaveIdAt(path), Is.EqualTo(expected));
        }

        private void AssertIsSavedWithId(string saveId)
        {
            Assert.That(EditorUtility.IsDirty(asset), Is.False);
            var savedText = File.ReadAllText(assetPath);
            Assume.That(savedText, Does.StartWith("%YAML"), "The asset must be saved as text for this test to be meaningful.");
            Assert.That(savedText, Does.Contain("saveId: " + saveId));
        }

        [Test]
        public void AssetsInOneFileGetDifferentSaveIds()
        {
            var subAsset = ScriptableObject.CreateInstance<ArcweaveProjectAsset>();
            subAsset.name = "Sub";
            AssetDatabase.AddObjectToAsset(subAsset, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);

            ArcweaveSaveIds.AssignAll(temporaryFolder);

            Assert.That(asset.SaveId, Is.EqualTo(AssetDatabase.AssetPathToGUID(assetPath)));
            Assert.That(subAsset.SaveId, Does.StartWith(AssetDatabase.AssetPathToGUID(assetPath) + "."));
            Assert.That(subAsset.SaveId, Is.Not.EqualTo(asset.SaveId));
        }

        [Test]
        public void IdSavedBeforeIdsHadOwnersIsKept()
        {
            // Saved by an earlier build of this change, which had no owner
            var guid = AssetDatabase.AssetPathToGUID(assetPath);
            asset.saveId = guid;

            Assert.That(ArcweaveSaveIds.Assign(asset), Is.True, "The id is marked as the asset's own");

            Assert.That(asset.SaveId, Is.EqualTo(guid));
            Assert.That(ArcweaveSaveIds.Assign(asset), Is.False);
        }

        private ArcweaveProjectAsset CreateAsset(string fileName)
        {
            var created = ScriptableObject.CreateInstance<ArcweaveProjectAsset>();
            AssetDatabase.CreateAsset(created, temporaryFolder + "/" + fileName);
            return created;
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
