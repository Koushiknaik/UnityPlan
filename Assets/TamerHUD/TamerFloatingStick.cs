using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Era.Hud
{
    // Keep the touch surface stationary while the visible pad follows the finger.
    public sealed class TamerFloatingStick : OnScreenControl, IPointerDownHandler,
        IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler, IEndDragHandler, ICanvasRaycastFilter
    {
        protected override string controlPathInternal { get; set; } = "<Gamepad>/leftStick";
        RectTransform pad, bg, thumb;
        Vector2 home;
        int? owner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        static void Install(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "village_sample") return;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                var main = canvas.transform.Find("MainScreen");
                if (!main || main.GetComponentInChildren<TamerFloatingStick>(true)) continue;
                var area = main.Find("Gameplay HUD/05  Movement/JoystickArea");
                if (!area) area = main.Find("JoystickArea");
                if (!area) continue;
                var stick = area.Find("Joystikc") as RectTransform;
                if (!stick) stick = area.Find("Joystick") as RectTransform;
                if (!stick) continue;
                var background = stick.Find("BG") as RectTransform;
                var handle = stick.Find("Handle") as RectTransform;
                if (!background || !handle) continue;

                // Keep all gameplay buttons above the movement surface.
                var go = new GameObject("Movement touch surface", typeof(RectTransform));
                go.SetActive(false);
                go.layer = main.gameObject.layer;
                var rect = (RectTransform)go.transform;
                rect.SetParent(main, false);
                rect.SetAsFirstSibling();
                rect.anchorMin = Vector2.zero;
                // Only new presses in the lower-left quarter can start movement.
                // Unity keeps sending drags to the original pointer outside this rect.
                rect.anchorMax = new Vector2(.5f, .5f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var hit = go.AddComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;
                var input = go.AddComponent<TamerFloatingStick>();
                input.pad = stick;
                input.bg = background;
                input.thumb = handle;
                foreach (var old in area.GetComponentsInChildren<OnScreenStick>(true))
                    old.enabled = false;
                foreach (var graphic in area.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
                go.SetActive(true);
                return;
            }
            Debug.LogWarning("Floating joystick could not find JoystickArea, BG and Handle.");
        }

        bool Available => pad && bg && thumb && pad.gameObject.activeInHierarchy &&
            Time.timeScale > 0 && (!DialogueUI.Instance || !DialogueUI.Instance.IsOpen) &&
            (!ScreenTransition.Instance || !ScreenTransition.Instance.IsTransitioning);

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) => Available;

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (owner.HasValue || e.button != PointerEventData.InputButton.Left || !Available) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                pad, e.position, e.pressEventCamera, out var point)) return;
            owner = e.pointerId;
            home = pad.anchoredPosition;
            pad.position += pad.TransformVector((Vector3)(point - Center(bg)));
            PlaceThumb(Vector2.zero);
            SendValueToControl(Vector2.zero);
        }

        // BG and Handle are siblings. Work in their parent's units, including
        // separate sprite scales, off-centre pivots and the safe-area HUD scale.
        Vector2 Center(RectTransform part) =>
            pad.InverseTransformPoint(part.TransformPoint(part.rect.center));

        static float Radius(RectTransform part)
        {
            var size = part.rect.size;
            return .5f * Mathf.Min(size.x * Mathf.Abs(part.localScale.x),
                                   size.y * Mathf.Abs(part.localScale.y));
        }

        void PlaceThumb(Vector2 offset)
        {
            thumb.localPosition += (Vector3)(Center(bg) + offset - Center(thumb));
        }

        public void OnDrag(PointerEventData e)
        {
            if (owner != e.pointerId) return;
            if (!Available) { Release(); return; }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                pad, e.position, e.pressEventCamera, out var point)) return;

            // The HUD Pad has a transparent margin. Match its gold rim.
            var image = bg.GetComponent<Image>();
            bool gold = image && image.sprite && image.sprite.name == "Pad";
            float rim = Radius(bg) * (gold ? 138f / 150f : 1f);
            float travel = Mathf.Max(1f, rim - Radius(thumb));
            Vector2 delta = point - Center(bg);
            Vector2 offset = Vector2.ClampMagnitude(delta, travel);
            // Beyond full tilt the base slides, so reversing needs no backtracking.
            pad.position += pad.TransformVector((Vector3)(delta - offset));
            PlaceThumb(offset);
            SendValueToControl(offset / travel);
        }

        public void OnPointerUp(PointerEventData e) { if (owner == e.pointerId) Release(); }
        public void OnEndDrag(PointerEventData e) => OnPointerUp(e);
        void Update() { if (owner.HasValue && !Available) Release(); }
        void OnApplicationFocus(bool focused) { if (!focused) Release(); }
        void OnApplicationPause(bool paused) { if (paused) Release(); }

        void Release()
        {
            if (!owner.HasValue) return;
            owner = null;
            SendValueToControl(Vector2.zero);
            if (pad) pad.anchoredPosition = home;
            if (pad && bg && thumb) PlaceThumb(Vector2.zero);
        }

        protected override void OnDisable()
        {
            Release();
            base.OnDisable();
        }
    }
}
