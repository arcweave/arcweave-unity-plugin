using Arcweave;
using Arcweave.Project;
using UnityEngine;

public class ArcweaveSaveHandler : MonoBehaviour
{
    // The key of saves made before each project had its own save, shared by every project, and the prefix of the
    // save keys of projects.
    internal const string LegacySaveKey = "arcweave_save";

    /// <summary>The key shared by every project, which the obsolete methods without a saveKey parameter use.</summary>
    [System.Obsolete("Every project shares this key, and ArcweavePlayer no longer saves under it. Use ArcweavePlayer.SaveKey, the key a player saves under.")]
    public const string SAVE_KEY = LegacySaveKey;

    /// <summary>
    /// The save key of a project: arcweave_save.&lt;saveId&gt;. ArcweavePlayer passes the SaveId of its project asset.
    /// </summary>
    public static string SaveKeyFor(string saveId)
    {
        return LegacySaveKey + "." + saveId;
    }

    [SerializeField, Tooltip("Activate to print debug logs for save handler")]
    private bool debug = false;

    [SerializeField, Min(0f), Tooltip("Saves that are not written to disk right away (autosaves) are written at most this many seconds later. " +
        "They are also written when the app is paused, loses focus or quits. This is the most progress a crash can lose.")]
    private float maxSecondsBeforeDiskWrite = 5f;

    // True when PlayerPrefs holds a save that is not on disk yet.
    private bool hasUnwrittenSave;
    // Time (unscaled) of the first save that is not on disk yet.
    private float unwrittenSince;

#region MonoBehaviour Callbacks
    private void Update()
    {
        if (hasUnwrittenSave && Time.unscaledTime - unwrittenSince >= maxSecondsBeforeDiskWrite)
        {
            WriteToDisk();
        }
    }

    // Mobile OSes can kill a paused app without calling OnApplicationQuit, so the save is written as soon as
    // the app goes to the background.
    private void OnApplicationPause(bool paused)
    {
        if (paused && hasUnwrittenSave) WriteToDisk();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && hasUnwrittenSave) WriteToDisk();
    }

    private void OnApplicationQuit()
    {
        if (hasUnwrittenSave) WriteToDisk();
    }

    // Once disabled or destroyed (e.g. a scene change) Update no longer runs, so nothing would write the pending save.
    // OnDisable also runs before OnDestroy.
    private void OnDisable()
    {
        if (hasUnwrittenSave)
        {
            WriteToDisk();
        }
    }
#endregion

    /// <summary>Stores the save under the old key shared by every project, which ArcweavePlayer no longer saves under.</summary>
    [System.Obsolete("Saves under the old key shared by every project, which ArcweavePlayer no longer uses. Use ArcweavePlayer.RequestSave().")]
    public bool HandleSaveRequest(string elementId, string variables, string visits, bool writeToDiskNow = true)
    {
        return HandleSaveRequest(LegacySaveKey, elementId, variables, visits, writeToDiskNow);
    }

    /// <summary>
    /// Stores the save in PlayerPrefs under the given save key (see <see cref="SaveKeyFor"/>). With writeToDiskNow false
    /// the disk write (PlayerPrefs.Save, a slow synchronous write) is postponed and batched with later saves: it happens
    /// within maxSecondsBeforeDiskWrite, or earlier when the app is paused, loses focus or quits, or the handler is disabled.
    /// A disabled handler writes right away.
    /// </summary>
    public bool HandleSaveRequest(string saveKey, string elementId, string variables, string visits, bool writeToDiskNow = true)
    {
        if(debug)
        {
            Debug.Log($"[ArcweaveSaveHandler] HandleSaveRequest() - Key: {saveKey}, ElementID: {elementId}, writeToDiskNow: {writeToDiskNow}");
            Debug.Log($"[ArcweaveSaveHandler] Variables to save: {variables}");
            Debug.Log($"[ArcweaveSaveHandler] Visits to save: {visits}");
        }

        PlayerPrefs.SetString(saveKey + "_currentElement", elementId);
        PlayerPrefs.SetString(saveKey + "_variables", variables);
        PlayerPrefs.SetString(saveKey + "_visits", visits);

        ScheduleDiskWrite(writeToDiskNow);
        return true;
    }

    // Writes PlayerPrefs to disk now, or within maxSecondsBeforeDiskWrite.
    private void ScheduleDiskWrite(bool writeToDiskNow)
    {
        // A disabled handler has no Update to write a postponed save later, so it writes right away.
        if (writeToDiskNow || !isActiveAndEnabled)
        {
            WriteToDisk();
        }
        else if (!hasUnwrittenSave)
        {
            hasUnwrittenSave = true;
            unwrittenSince = Time.unscaledTime;
        }
    }

    /// <summary>Writes PlayerPrefs to disk now, including any save that was postponed.</summary>
    public void WriteToDisk()
    {
        PlayerPrefs.Save();
        hasUnwrittenSave = false;

        if (debug)
        {
            Debug.Log("[ArcweaveSaveHandler] Save written to disk");
        }
    }


    /// <summary>Reads the save stored under the old key shared by every project, which ArcweavePlayer no longer saves under.</summary>
    [System.Obsolete("Reads the old key shared by every project, which ArcweavePlayer no longer uses. Use ArcweavePlayer.RequestLoad().")]
    public bool HandleLoadRequest(out string elementId, out string variables, out string visits)
    {
        return HandleLoadRequest(LegacySaveKey, out elementId, out variables, out visits);
    }

    /// <summary>Reads the save stored under the given save key. See <see cref="SaveKeyFor"/>.</summary>
    public bool HandleLoadRequest(string saveKey, out string elementId, out string variables, out string visits)
    {
        if (debug)
        {
            Debug.Log($"[ArcweaveSaveHandler] HandleLoadRequest() called - Key: {saveKey}");
        }

        elementId = null;
        variables = null;
        visits = null;

        if (!HasSave(saveKey))
        {
            Debug.LogWarning("[ArcweaveSaveHandler] No saved state found");
            return false;
        }

        elementId = PlayerPrefs.GetString(saveKey + "_currentElement");
        variables = PlayerPrefs.GetString(saveKey + "_variables");
        visits = PlayerPrefs.GetString(saveKey + "_visits");

        if (debug)
        {
            Debug.Log($"[ArcweaveSaveHandler] Loaded - Element ID: {elementId}, Variables: {variables}");
        }

        if (string.IsNullOrEmpty(elementId) || string.IsNullOrEmpty(variables))
        {
            Debug.LogWarning("[ArcweaveSaveHandler] Saved state is invalid");
            return false;
        }

        return true;
    }

    /// <summary>Deletes the save stored under the old key shared by every project, not the saves of ArcweavePlayer.</summary>
    [System.Obsolete("Deletes the save under the old key shared by every project, not ArcweavePlayer's save. Use ArcweavePlayer.ResetSave().")]
    public void ResetSave()
    {
        ResetSave(LegacySaveKey);
    }

    /// <summary>Deletes the save stored under the given save key. See <see cref="SaveKeyFor"/>.</summary>
    public void ResetSave(string saveKey)
    {
        DeleteKeys(saveKey);
        WriteToDisk();

        if (debug)
        {
            Debug.Log("Save state reset");
        }
    }

    /// <summary>True when a complete save is stored under the old key shared by every project. Ignores the saves of ArcweavePlayer.</summary>
    [System.Obsolete("Checks the old key shared by every project, not ArcweavePlayer's save. Use ArcweavePlayer.HasSave().")]
    public bool HasSave()
    {
        return HasSave(LegacySaveKey);
    }

    /// <summary>True when a complete save is stored under the given save key. See <see cref="SaveKeyFor"/>.</summary>
    public bool HasSave(string saveKey)
    {
        return PlayerPrefs.HasKey(saveKey + "_currentElement")
            && PlayerPrefs.HasKey(saveKey + "_variables")
            && PlayerPrefs.HasKey(saveKey + "_visits");
    }

    // True when any part of a save is stored under the key, eg. a save made before visits were saved.
    internal bool HasAnySaveKey(string saveKey)
    {
        return PlayerPrefs.HasKey(saveKey + "_currentElement")
            || PlayerPrefs.HasKey(saveKey + "_variables")
            || PlayerPrefs.HasKey(saveKey + "_visits");
    }

    // True when the save under the key is complete and has the element and variables HandleLoadRequest needs.
    private bool HasLoadableSave(string saveKey)
    {
        return HasSave(saveKey)
            && !string.IsNullOrEmpty(PlayerPrefs.GetString(saveKey + "_currentElement"))
            && !string.IsNullOrEmpty(PlayerPrefs.GetString(saveKey + "_variables"));
    }

    /// <summary>
    /// Moves a save from one save key to another, replacing any save there, and deletes it from the first.
    /// Returns false, and changes nothing, if there is no save that HandleLoadRequest could load (complete, with an
    /// element and variables), so a valid save is never replaced by one that can't be loaded. Moving a save to its own
    /// key keeps it. The disk write is postponed, as for an autosave.
    /// </summary>
    public bool MoveSave(string fromSaveKey, string toSaveKey)
    {
        if (!HasLoadableSave(fromSaveKey))
        {
            return false;
        }
        // A null key and an empty one store the save in the same place
        if (string.Equals(fromSaveKey ?? "", toSaveKey ?? "", System.StringComparison.Ordinal))
        {
            return true;
        }

        PlayerPrefs.SetString(toSaveKey + "_currentElement", PlayerPrefs.GetString(fromSaveKey + "_currentElement"));
        PlayerPrefs.SetString(toSaveKey + "_variables", PlayerPrefs.GetString(fromSaveKey + "_variables"));
        PlayerPrefs.SetString(toSaveKey + "_visits", PlayerPrefs.GetString(fromSaveKey + "_visits"));
        DeleteKeys(fromSaveKey);
        ScheduleDiskWrite(false);

        if (debug)
        {
            Debug.Log($"[ArcweaveSaveHandler] Save moved from {fromSaveKey} to {toSaveKey}");
        }
        return true;
    }

    private static void DeleteKeys(string saveKey)
    {
        PlayerPrefs.DeleteKey(saveKey + "_currentElement");
        PlayerPrefs.DeleteKey(saveKey + "_variables");
        PlayerPrefs.DeleteKey(saveKey + "_visits");
    }
}
