using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Arcweave.Project;

namespace Arcweave
{
    /// <summary>
    /// Default example GUI for the ArcweavePlayer.
    /// Displays narrative content, cover images, and interactive choice buttons.
    /// </summary>
    public class ArcweavePlayerUI : MonoBehaviour
    {
        [Header("Core")]
        public ArcweavePlayer player;

        [Header("Text Display")]
        public Text content;
        [Tooltip("Text shown when element has no content")]
        public string noContentText = "<i>[ No Content ]</i>";
        [Tooltip("Text shown for empty options")]
        public string emptyOptionText = "<i>[ N/A ]</i>";
        [Tooltip("Text shown for continue button")]
        public string continueButtonText = "Continue";
        [Tooltip("Text shown for restart button")]
        public string restartButtonText = "Restart";

        [Header("Images")]
        public RawImage cover;
        [Tooltip("Optional: Character/entity portrait image")]
        public RawImage componentCover;

        [Header("Buttons")]
        public Button buttonTemplate;
        public Button saveButton;
        public Button loadButton;

        [Header("Animation")]
        [Tooltip("Enable fade in/out animations")]
        public bool enableFade = true;
        [Range(0.1f, 2f)]
        [Tooltip("Duration of fade in/out animations")]
        public float crossfadeTime = 0.5f;

        private List<Button> tempButtons = new List<Button>();

        void OnEnable() {

            if(player == null)
            {
                gameObject.SetActive(false);
                Debug.LogWarning("No ArcweavePlayer assigned to ArcweavePlayerUI. Disabling UI.");
                return;
            }

            buttonTemplate.gameObject.SetActive(false);
            InitializeImage(cover);
            InitializeImage(componentCover);

            saveButton.onClick.AddListener(Save);
            loadButton.onClick.AddListener(Load);


            RefreshSaveButtons();

            player.onProjectStart += OnProjectStart;
            player.onElementEnter += OnElementEnter;
            player.onSavesReset += RefreshSaveButtons;
            player.onSaved += RefreshSaveButtons;
            player.onElementOptions += OnElementOptions;
            player.onWaitInputNext += OnWaitInputNext;
            player.onProjectFinish += OnProjectFinish;
        }

        void OnDisable() {

            if(player == null)
            {
                return;
            }

            saveButton.onClick.RemoveListener(Save);
            loadButton.onClick.RemoveListener(Load);

            player.onProjectStart -= OnProjectStart;
            player.onElementEnter -= OnElementEnter;
            player.onSavesReset -= RefreshSaveButtons;
            player.onSaved -= RefreshSaveButtons;
            player.onElementOptions -= OnElementOptions;
            player.onWaitInputNext -= OnWaitInputNext;
            player.onProjectFinish -= OnProjectFinish;
        }

        void Save() {
            if (player == null || !player.CanSave)
            {
                return;
            }

            // Load is refreshed from onSaved, so it only shows once the save handler actually stored a save.
            player.RequestSave();
        }

        void Load() {

            if (player == null)
            {
                return;
            }

            var previousButtons = new List<Button>(tempButtons);
            tempButtons.Clear();
            bool hasLoadedState = player.RequestLoad();
            if (hasLoadedState)
            {
                foreach (var button in previousButtons)
                {
                    Destroy(button.gameObject);
                }
            }
            else
            {
                tempButtons.AddRange(previousButtons);
            }

        }

        /// <summary>
        /// With AutoSaveAlways the save is overwritten at every element, so Save and Load are hidden.
        /// With Manual, Load is shown only when a save exists.
        /// </summary>
        void RefreshSaveButtons() {
            var manual = player.saveMode == SaveMode.Manual;
            saveButton.gameObject.SetActive(manual);
            loadButton.gameObject.SetActive(manual && player.HasSave());
        }

        ///----------------------------------------------------------------------------------------------
        /// Event Handlers
        ///----------------------------------------------------------------------------------------------

        // A start can come from outside this UI (e.g. RestartProject() from the inspector) while options are on
        // screen. Those options belong to the previous run, so they are removed.
        void OnProjectStart(Project.Project p)
        {
            ClearTempButtons();
            // The start may have moved a save made by an earlier version to this project's key, after OnEnable checked it
            RefreshSaveButtons();
        }

        void OnElementEnter(Element e)
        {
            DisplayElementContent(e);
        }

        void DisplayElementContent(Element e)
        {
            DisplayText(e);
            DisplayImage(cover, e.GetCoverOrFirstComponentImage());

            var elementHasCover = e.GetCoverImage() != null;
            DisplayImage(componentCover, elementHasCover ? e.GetFirstComponentCoverImage() : null);
        }

        void OnElementOptions(Options options, System.Action<int> callback)
        {
            DisplayOptionButtons(options, callback);
        }

        private void DisplayOptionButtons(Options options, System.Action<int> callback)
        {
            for (var i = 0; i < options.Paths.Count; i++)
            {
                var index = i;
                var text = !string.IsNullOrEmpty(options.Paths[i].text) ? options.Paths[i].text : emptyOptionText;
                MakeButton(text, () => callback(index));
            }
        }

        void OnWaitInputNext(System.Action callback) {
            MakeButton(continueButtonText, callback);
        }

        void OnProjectFinish(Project.Project p) {
            // PlayProject() restarts the project that ran from a clean state without clearing the save (in AutoSaveAlways
            // the first element's autosave overwrites it); RestartProject() would also delete it.
            MakeButton(restartButtonText, player.PlayProject);
        }

        ///----------------------------------------------------------------------------------------------
        /// UI Display Methods
        ///----------------------------------------------------------------------------------------------

        void DisplayText(Element e) {
            content.text = e.HasContent() ? e.RuntimeContent : noContentText;

            if (enableFade) {
                content.canvasRenderer.SetAlpha(0);
                content.CrossFadeAlpha(1f, crossfadeTime, false);
            } else {
                content.canvasRenderer.SetAlpha(1);
            }
        }

        void DisplayImage(RawImage image, Texture2D texture) {
            if (image == null) return;
            StartCoroutine(FadeImage(image, texture));
        }

        System.Collections.IEnumerator FadeImage(RawImage image, Texture2D texture) {
            if (enableFade && image.gameObject.activeSelf && image.texture != texture) {
                image.CrossFadeAlpha(0f, crossfadeTime, false);
                yield return new WaitForSeconds(crossfadeTime);
            }

            if (texture != null) {
                image.gameObject.SetActive(true);
                image.texture = texture;
                UpdateAspectRatio(image, texture);

                if (enableFade) {
                    image.canvasRenderer.SetAlpha(0);
                    image.CrossFadeAlpha(1f, crossfadeTime, false);
                } else {
                    image.canvasRenderer.SetAlpha(1);
                }
            } else {
                image.gameObject.SetActive(false);
                image.texture = null;
            }
        }

        void InitializeImage(RawImage image) {
            if (image != null) {
                image.gameObject.SetActive(false);
                image.canvasRenderer.SetAlpha(0);
            }
        }

        void UpdateAspectRatio(RawImage image, Texture2D texture) {
            var fitter = image.GetComponent<AspectRatioFitter>();
            if (fitter != null) {
                fitter.aspectRatio = (float)texture.width / texture.height;
            }
        }

        ///----------------------------------------------------------------------------------------------
        /// Button Management
        ///----------------------------------------------------------------------------------------------

        Button MakeButton(string label, System.Action onClick) {
            var button = Instantiate(buttonTemplate, buttonTemplate.transform.parent, false);
            button.transform.localPosition = buttonTemplate.transform.localPosition;
            button.gameObject.SetActive(true);
            tempButtons.Add(button);

            var text = button.GetComponentInChildren<Text>();
            text.text = label;

            var image = button.GetComponent<Image>();
            if (enableFade) {
                text.canvasRenderer.SetAlpha(0);
                text.CrossFadeAlpha(1f, crossfadeTime, false);
                image.canvasRenderer.SetAlpha(0);
                image.CrossFadeAlpha(1f, crossfadeTime, false);
            } else {
                text.canvasRenderer.SetAlpha(1);
                image.canvasRenderer.SetAlpha(1);
            }

            button.onClick.AddListener(() => {
                ClearTempButtons();
                onClick();
            });

            return button;
        }

        void ClearTempButtons() {
            foreach (var button in tempButtons)
            {
                Destroy(button.gameObject);
            }
            tempButtons.Clear();
        }
    }
}
