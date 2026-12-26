using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Era.Hud
{
    [DisallowMultipleComponent]
    public sealed class TamerGlint : MonoBehaviour
    {
        public Sprite star;
        public Vector2 sparkleAnchor = new Vector2(.5f,.76f);
        public float diameter = 38f;
        Image shine;

        void OnEnable()
        {
            if (star) StartCoroutine(Pulse());
        }
        void OnDisable()
        {
            StopAllCoroutines();
            if (shine) shine.enabled=false;
        }
        IEnumerator Pulse()
        {
            if (!shine)
            {
                var go=new GameObject("Crystal glint",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(LayoutElement));
                go.layer=gameObject.layer;
                go.GetComponent<LayoutElement>().ignoreLayout=true;
                go.transform.SetParent(transform,false);
                shine=go.GetComponent<Image>();
                shine.raycastTarget=false;
            }
            shine.sprite=star;
            var rt=shine.rectTransform;
            rt.anchorMin=rt.anchorMax=sparkleAnchor;
            rt.anchoredPosition=Vector2.zero;
            rt.sizeDelta=Vector2.one*diameter;
            shine.enabled=false;
            yield return new WaitForSecondsRealtime(.18f);
            while(true)
            {
                shine.enabled=true;
                for(float t=0;t<1;t+=Time.unscaledDeltaTime/.94f)
                {
                    float a=Mathf.Sin(t*Mathf.PI);
                    shine.color=new Color(1,1,1,a*a);
                    rt.localScale=Vector3.one*(.25f+.86f*a);
                    rt.localRotation=Quaternion.Euler(0,0,74*t-37);
                    yield return null;
                }
                shine.enabled=false;
                yield return new WaitForSecondsRealtime(3.6f);
            }
        }
    }
}
