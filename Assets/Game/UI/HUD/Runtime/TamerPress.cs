using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Era.Hud
{
    // Attach only to ordinary buttons. Hold, drag, joystick and scroll targets
    // keep their own pointer handling.
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class TamerPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Button button;
        Vector3 idle;
        Coroutine motion;
        bool pressed;
        void Awake() => button = GetComponent<Button>();
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !button.IsInteractable() || pressed) return;
            if (motion == null) idle = transform.localScale;
            pressed = true;
            Animate(.95f,.075f);
        }
        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) => Release();
        void Release()
        {
            if (!pressed) return;
            pressed = false;
            Animate(1,.15f);
        }
        void Animate(float factor,float seconds)
        {
            if (motion != null) StopCoroutine(motion);
            motion = StartCoroutine(Ease(idle*factor, seconds));
        }
        IEnumerator Ease(Vector3 end,float duration)
        {
            var start = transform.localScale;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/duration)
            {
                float s=t-1;
                float f=pressed ? 1+s*s*s : 1+2.4f*s*s*s+1.4f*s*s;
                transform.localScale=Vector3.LerpUnclamped(start,end,f);
                yield return null;
            }
            transform.localScale=end;
            motion=null;
        }
        void OnDisable()
        {
            if (motion!=null) StopCoroutine(motion);
            if (pressed || motion!=null) transform.localScale=idle;
            motion=null;
            pressed=false;
        }
    }
}
