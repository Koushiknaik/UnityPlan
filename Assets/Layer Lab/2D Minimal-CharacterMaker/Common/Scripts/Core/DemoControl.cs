using UnityEngine;
using UnityEngine.UI;

namespace LayerLab.ArtMakerUnity
{
    /// <summary>
    /// Main demo controller that initializes and orchestrates all UI panels,
    /// the player, camera, and color systems on scene start.
    /// </summary>
    public class DemoControl : MonoBehaviour
    {
        private const string PathDiscord = "https://discord.gg/qCsVSHHcY7";
        private const string PathFacebook = "https://www.facebook.com/layerlab";
        private const string PathYoutube = "https://www.youtube.com/@LayerlabGameAssets";
        private const string PathAssetStore = "https://assetstore.unity.com/publishers/5232";

        [Header("Core")] [SerializeField] private Player player;
        [SerializeField] private CameraControl cameraControl;

        [Header("UI Panels")] [SerializeField] private AnimationControl animationControl;
        [SerializeField] private PanelPartsControl panelPartsControl;
        [SerializeField] private PanelPartsListControl panelPartsListControl;
        [SerializeField] private ColorPicker colorPicker;
        [SerializeField] private ColorPresetManager colorPresetManager;
        [SerializeField] private ColorFavoriteManager colorFavoriteManager;

        [Header("Preset")]
        [Tooltip("ScriptableObject used for preset slots 1-10 of PanelPartsControl. Falls back to the PanelPartsControl inspector value if left empty.")]
        [SerializeField] private PresetData equipmentPresetData;
        [Tooltip("Index of the preset slot (0-9) to auto-apply on game start. Set to -1 to disable auto-apply.")]
        [SerializeField] private int startupPresetSlot = 0;

        [Header("Randomize")]
        [Tooltip("Forces the helmet to always be equipped when RandomizeCharacter() is called. By default, RandomizeAll unequips the Helmet with 50% probability.")]
        [SerializeField] private bool forceHelmet;

        /// <summary>
        /// The Player instance managed by this demo controller.
        /// </summary>
        public Player Player => player;

        [Header("Part families")]
        [SerializeField] private GameObject familyControls;
        [SerializeField] private Button buttonMan;
        [SerializeField] private Button buttonDemon;
        private bool manSelected = true;
        private bool demonSelected;

        public void ToggleMan()
        {
            manSelected = !manSelected;
            if (!manSelected && !demonSelected) demonSelected = true;
            ApplyFamilies();
        }

        public void ToggleDemon()
        {
            demonSelected = !demonSelected;
            if (!manSelected && !demonSelected) manSelected = true;
            ApplyFamilies();
        }

        private void ApplyFamilies()
        {
            var pm = player.PartsManager;
            pm.SetPartFamilies(manSelected, demonSelected);
            manSelected = pm.IncludeMan;
            demonSelected = pm.IncludeDemon;
            bool hasDemon = pm.HasDemonParts;
            if (familyControls) familyControls.SetActive(hasDemon);
            SetFamilyDim(buttonMan, manSelected);
            SetFamilyDim(buttonDemon, demonSelected);
            if (panelPartsControl) panelPartsControl.RefreshCurrentSlot();
        }

        private static void SetFamilyDim(Button button, bool selected)
        {
            if (!button) return;
            var group = button.GetComponent<CanvasGroup>();
            if (group) group.alpha = selected ? 1f : 0.3f;
        }

        private void Awake()
        {
            DemoInputCompatibility.Configure(gameObject.scene);
        }

        private void Start()
        {
            player.Init();
            if (cameraControl != null) cameraControl.Init(player.transform);
            if (colorPicker != null) colorPicker.Init(player.PartsManager);
            if (colorPresetManager != null) colorPresetManager.Init(player.PartsManager);
            if (colorFavoriteManager != null) colorFavoriteManager.Init();
            if (panelPartsListControl != null) panelPartsListControl.Init(player.PartsManager);
            if (panelPartsControl != null)
                panelPartsControl.Init(player.PartsManager, panelPartsListControl, equipmentPresetData, startupPresetSlot);
            if (animationControl != null) animationControl.Init(player.PartsManager);
            if (buttonMan) buttonMan.onClick.AddListener(ToggleMan);
            if (buttonDemon) buttonDemon.onClick.AddListener(ToggleDemon);
            ApplyFamilies();
        }

        /// <summary>
        /// Randomizes all character parts and colors (Skin, Hair, Eye), then refreshes the UI.
        /// </summary>
        public void RandomizeCharacter()
        {
            var pm = player.PartsManager;
            pm.RandomizeAll();
            colorPresetManager.SetRandomColor(ColorTargetType.Skin);
            colorPresetManager.SetRandomColor(ColorTargetType.Hair);
            colorPresetManager.SetRandomColor(ColorTargetType.Beard);

            // RandomizeAll unequips the Helmet with 50% probability. When the inspector
            // toggle is enabled, force the helmet to remain equipped.
            if (forceHelmet)
            {
                var helmets = pm.GetAvailableIndices(PartsType.Helmet);
                int helmetCount = helmets.Count;
                if (helmetCount > 0)
                {
                    int idx = pm.GetActiveIndex(PartsType.Helmet);
                    if (!helmets.Contains(idx)) idx = helmets[Random.Range(0, helmetCount)];
                    pm.EquipParts(PartsType.Helmet, idx);
                    pm.ToggleParts(PartsType.Helmet, true);
                }
            }

            // Refresh the parts list of the currently selected category
            if (panelPartsControl != null)
                panelPartsControl.RefreshCurrentSlot();
        }


        public void OnClickDiscord()
        {
            Application.OpenURL(PathDiscord);
        }

        public void OnClickFacebook()
        {
            Application.OpenURL(PathFacebook);
        }

        public void OnClickYoutube()
        {
            Application.OpenURL(PathYoutube);
        }

        public void OnClickAssetstore()
        {
            Application.OpenURL(PathAssetStore);
        }

        /// <summary>
        /// Resets the character to the initial state (PartsManager.Init() output).
        /// Does not change PanelPartsControl preset index.
        /// </summary>
        public void OnClickResetAll()
        {
            if (player == null) return;
            var pm = player.PartsManager;
            if (pm == null) return;
            pm.ResetAll();
            ApplyFamilies();
            if (panelPartsControl != null)
                panelPartsControl.RefreshCurrentSlot();
        }
    }
}