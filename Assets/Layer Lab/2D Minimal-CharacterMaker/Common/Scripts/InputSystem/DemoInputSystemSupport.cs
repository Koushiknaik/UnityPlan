using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace LayerLab.ArtMakerUnity.InputSystemSupport
{
    /// <summary>Optional support for projects using only the new Input System.</summary>
    public static class DemoInputSystemSupport
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            DemoInputCompatibility.ConfigureNewInput = Configure;
        }

        private static void Configure(Scene scene)
        {
            foreach (var eventSystem in Object.FindObjectsOfType<EventSystem>(true))
            {
                if (eventSystem.gameObject.scene != scene) continue;
                foreach (var legacy in eventSystem.GetComponents<StandaloneInputModule>())
                    legacy.enabled = false;

                var module = eventSystem.GetComponent<InputSystemUIInputModule>();
                if (!module)
                    module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                // OnEnable assigns Unity's default UI actions if none exist.
                // Existing custom actions are retained.
                module.enabled = true;
            }
        }
    }
}
