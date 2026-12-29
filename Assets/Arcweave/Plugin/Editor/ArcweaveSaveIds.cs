#if UNITY_EDITOR

using System;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Arcweave
{
    ///<summary>Gives every project asset its own save id: the asset's GUID, set when the id is empty, and again when the asset
    /// was duplicated (its generated id belongs to another asset). An id set by hand is always kept, even if it is another
    /// asset's GUID, so several assets can share one save. Ids are set before entering Play mode and before a player
    /// build, so the build doesn't fall back to the asset name for the project assets under Assets.</summary>
    [InitializeOnLoad]
    public class ArcweaveSaveIds : IPreprocessBuildWithReport
    {
        private const string AssetsFolder = "Assets";

        static ArcweaveSaveIds()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            AssignAll();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if ( change == PlayModeStateChange.ExitingEditMode )
            {
                AssignAll();
            }
        }

        ///<summary>Sets the save id of every project asset under Assets that needs one, and saves the assets with unsaved changes.</summary>
        internal static void AssignAll()
        {
            AssignAll(AssetsFolder);
        }

        ///<summary>Does the same as <see cref="AssignAll()"/> for the project assets under the given folder only.</summary>
        internal static void AssignAll(string folder)
        {
            foreach ( var path in AssetDatabase.FindAssets("t:ArcweaveProjectAsset", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct() )
            {
                foreach ( var asset in AssetDatabase.LoadAllAssetsAtPath(path).OfType<ArcweaveProjectAsset>() )
                {
                    AssignAndSave(asset);
                }
            }
        }

        ///<summary>Sets the asset's save id if it needs one, as <see cref="Assign"/> does, and saves the asset if it has
        /// unsaved changes. The id may have been set earlier without being saved, eg. by the inspector, and a build would then
        /// use the old one on disk. Returns true if the id changed now.</summary>
        public static bool AssignAndSave(ArcweaveProjectAsset asset)
        {
            if ( asset == null || !CanSaveIdAt(AssetDatabase.GetAssetPath(asset)) )
            {
                return false;
            }
            bool hasChanged = Assign(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return hasChanged;
        }

        ///<summary>Sets the asset's save id to its own id (its GUID) if the save id is empty, or was generated for another
        /// asset that still exists, which means this asset is a duplicate. An id set by hand is kept, and so is the id of a
        /// duplicate whose original was deleted, so the saves made with it still load. Marks the asset dirty and returns
        /// true if anything changed. Does nothing for an asset that isn't saved under Assets.</summary>
        internal static bool Assign(ArcweaveProjectAsset asset)
        {
            if ( asset == null || !CanSaveIdAt(AssetDatabase.GetAssetPath(asset)) )
            {
                return false;
            }
            var ownId = OwnId(asset);
            if ( string.IsNullOrEmpty(ownId) )
            {
                return false;
            }
            if ( asset.saveIdOwner == ownId && !string.IsNullOrEmpty(asset.saveId) )
            {
                return false;
            }

            if ( string.IsNullOrEmpty(asset.saveId) || IsDuplicate(asset) )
            {
                asset.saveId = ownId;
            }
            else if ( string.IsNullOrEmpty(asset.saveIdOwner) && asset.saveId != ownId )
            {
                // Set by hand: kept, even when it is the id of another asset, to share its save.
                return false;
            }

            // The id now belongs to this asset: its own GUID (also one typed by hand, or saved before ids had owners), or
            // the id of a deleted original.
            asset.saveIdOwner = ownId;
            EditorUtility.SetDirty(asset);
            return true;
        }

        ///<summary>True for the path of an asset under Assets. Project assets in packages are read-only, so an id set on them
        /// could not be saved.</summary>
        internal static bool CanSaveIdAt(string path)
        {
            return path != null && path.StartsWith(AssetsFolder + "/", StringComparison.OrdinalIgnoreCase);
        }

        // The id was generated for another project asset, which still exists.
        private static bool IsDuplicate(ArcweaveProjectAsset asset)
        {
            var owner = asset.saveIdOwner;
            if ( string.IsNullOrEmpty(owner) )
            {
                return false;
            }
            var separator = owner.IndexOf('.');
            var guid = separator < 0 ? owner : owner.Substring(0, separator);
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if ( string.IsNullOrEmpty(path) )
            {
                return false;
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<ArcweaveProjectAsset>().Any(other => other != asset && OwnId(other) == owner);
        }

        // The asset's GUID. Project assets added to another asset's file share its GUID, so they also get their local file id.
        private static string OwnId(ArcweaveProjectAsset asset)
        {
            if ( !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long localId) || string.IsNullOrEmpty(guid) )
            {
                return "";
            }
            return AssetDatabase.IsMainAsset(asset) ? guid : guid + "." + localId.ToString(CultureInfo.InvariantCulture);
        }
    }
}

#endif
