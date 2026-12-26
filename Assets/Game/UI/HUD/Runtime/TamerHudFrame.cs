using UnityEngine;

namespace Era.Hud
{
    // Layout only. Never change the canvas scaler used by other screens.
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class TamerHudFrame : MonoBehaviour
    {
        RectTransform frame, host;
        Rect lastSafe, lastHost;
        int width, height;
        void OnEnable()
        {
            frame = (RectTransform)transform;
            host = transform.parent as RectTransform;
            width = 0;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (!host || Screen.width < 1 || Screen.height < 1) return;
            Rect safe = Screen.safeArea, rect = host.rect;
            if (safe.width <= 0 || safe.height <= 0 || rect.width <= 0 || rect.height <= 0) return;
            if (safe == lastSafe && rect == lastHost && width == Screen.width && height == Screen.height) return;
            lastSafe = safe;
            lastHost = rect;
            width = Screen.width;
            height = Screen.height;
            Vector2 units = new Vector2(rect.width / width, rect.height / height);
            Vector2 size = Vector2.Scale(safe.size, units);
            float scale = Mathf.Min(1f, Mathf.Min(size.x / 1800f, size.y / 900f));
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
            frame.anchoredPosition = Vector2.Scale(safe.center, units) - rect.size * .5f;
            frame.sizeDelta = size / scale;
            frame.localScale = new Vector3(scale, scale, 1);
        }
    }
}
