#if UNITY_EDITOR

using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Arcweave
{
    ///<summary>Gives every project asset its own save id: the asset's GUID, set when the id is empty, and again when the asset
    /// was duplicated (its id is the GUID of another project asset). An id typed in the inspector is kept, so several assets can share one.
    /// Ids are set before entering Play mode and before a build, so a build never falls back to the asset name.</summary>
    [InitializeOnLoad]
    internal class ArcweaveSaveIds : IPreprocessBuildWithReport
    {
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

        ///<summary>Sets the save id of every project asset that needs one, and saves the assets that changed.</summary>
        internal static void AssignAll()
        {
            foreach ( var path in AssetDatabase.FindAssets("t:ArcweaveProjectAsset").Select(AssetDatabase.GUIDToAssetPath).Distinct() )
            {
                foreach ( var asset in AssetDatabase.LoadAllAssetsAtPath(path).OfType<ArcweaveProjectAsset>() )
                {
                    if ( Assign(asset) )
                    {
                        AssetDatabase.SaveAssetIfDirty(asset);
                    }
                }
            }
        }

        ///<summary>Sets the asset's save id to its GUID if the id is empty or is the GUID of another project asset, and marks the asset dirty.
        /// Returns true if the id changed. Does nothing for an asset that isn't saved in the project.</summary>
        internal static bool Assign(ArcweaveProjectAsset asset)
        {
            var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
            if ( string.IsNullOrEmpty(guid) || asset.saveId == guid )
            {
                return false;
            }
            if ( !string.IsNullOrEmpty(asset.saveId) && !IsGuidOfAnotherProjectAsset(asset.saveId) )
            {
                return false;
            }

            asset.saveId = guid;
            EditorUtility.SetDirty(asset);
            return true;
        }

        // A duplicated asset keeps the original's id, which is the original's GUID. If the original was deleted, the id is kept:
        // nothing else uses it, and changing it would lose the saves made with it.
        private static bool IsGuidOfAnotherProjectAsset(string id)
        {
            if ( !GUID.TryParse(id, out _) )
            {
                return false;
            }
            var path = AssetDatabase.GUIDToAssetPath(id);
            if ( string.IsNullOrEmpty(path) )
            {
                return false;
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<ArcweaveProjectAsset>().Any();
        }
    }
}

#endif
