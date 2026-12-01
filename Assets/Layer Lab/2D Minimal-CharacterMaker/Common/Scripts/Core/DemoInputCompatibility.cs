using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace LayerLab.ArtMakerUnity
{
    /// <summary>Configures only the demo scene, without changing the project's input settings.</summary>
    public static class DemoInputCompatibility
    {
        // Registered by the optional Input System assembly before scene objects awaken.
        public static Action<Scene> ConfigureNewInput { private get; set; }

        public static void Configure(Scene scene)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            if (ConfigureNewInput != null)
            {
                ConfigureNewInput(scene);
                return;
            }
            // Prevent a missing optional integration from flooding the Console every frame.
            foreach (var module in UnityEngine.Object.FindObjectsOfType<StandaloneInputModule>(true))
                if (module.gameObject.scene == scene) module.enabled = false;
            Debug.LogError("Character Maker: Input System support is missing. Reimport Common/Scripts/InputSystem from the base asset.");
#endif
        }
    }
}
