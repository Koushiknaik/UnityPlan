using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Canvas))]
public sealed class ValleyMenu : MonoBehaviour
{
    public RectTransform backdrop, actions, prompt;
    public Button newDemo, cancel;
    public Sprite spark;
    [Range(0,32)] public int fireflies = 16;
    CanvasGroup group;
    RectTransform canvasRect;
    Image[] lights;
    Rect safe;
    Vector2 size;
    bool modal;

    void Awake()
    {
        canvasRect = (RectTransform)transform;
        group = actions.gameObject.AddComponent<CanvasGroup>();
        foreach(var button in GetComponentsInChildren<Button>(true))
            if (!button.GetComponent<Era.Hud.TamerPress>()) button.gameObject.AddComponent<Era.Hud.TamerPress>();
        foreach (var img in actions.GetComponentsInChildren<Image>(true))
            if (img.type==Image.Type.Simple && img.sprite) img.preserveAspect=true;
        foreach (var img in prompt.GetComponentsInChildren<Image>(true))
            if (img.type==Image.Type.Simple && img.sprite) img.preserveAspect=true;
        var crest=actions.Find("Title");
        if (crest && !crest.GetComponent<Era.Hud.TamerGlint>())
        {
            var shine=crest.gameObject.AddComponent<Era.Hud.TamerGlint>();
            shine.enabled=false;
            shine.star=spark;
            shine.sparkleAnchor=new Vector2(.50f,.76f);
            shine.diameter=106;
            shine.enabled=true;
        }
        lights = new Image[fireflies];
        for (int i=0; i<lights.Length; ++i)
        {
            var go = new GameObject("Firefly", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(backdrop,false);
            var light = lights[i] = go.GetComponent<Image>();
            light.sprite = spark;
            light.raycastTarget = false;
            light.rectTransform.sizeDelta = Vector2.one * (11 + (i*7)%16);
        }
        Fit();
    }

    void Fit()
    {
        safe = Screen.safeArea;
        size = canvasRect.rect.size;
        if (size.x<=0 || size.y<=0) return;
        float width = Mathf.Max(size.x, size.y*1.77778f);
        backdrop.sizeDelta = new Vector2(width,width/1.77778f);
        // Keep the companions visible on wide screens.
        backdrop.anchoredPosition = Vector2.up * (backdrop.sizeDelta.y-size.y)*.04f;
        float inset = safe.xMin*size.x/Mathf.Max(1,Screen.width);
        float scale = Mathf.Min(1f, (size.x-inset)/1920f);
        actions.localScale = Vector3.one * scale;
        actions.anchoredPosition = new Vector2(inset+(size.x-inset)*.221f,0);
        prompt.localScale = Vector3.one*Mathf.Min(1,size.x*.92f/1000f);
    }

    void LateUpdate()
    {
        if (safe!=Screen.safeArea || size!=canvasRect.rect.size) Fit();
        bool open = prompt.gameObject.activeInHierarchy;
        if (open!=modal)
        {
            modal=open;
            group.interactable = !open;
            group.blocksRaycasts = !open;
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(open ? cancel.gameObject : newDemo.gameObject);
        }
        float t=Time.unscaledTime;
        for(int i=0;i<lights.Length;i++)
        {
            float phase=i*2.39996f;
            float x=Mathf.Repeat(.037f+i*.618034f,1f);
            float y=Mathf.Repeat(phase*.33f+t*(.018f+.002f*(i%5)),1f);
            lights[i].rectTransform.anchoredPosition = new Vector2(
                (x-.5f)*backdrop.rect.width+Mathf.Sin(phase+t*.62f)*24,
                (y-.5f)*size.y);
            lights[i].color=new Color(1,1,1,Mathf.Sin(y*Mathf.PI)*(.54f+.36f*Mathf.Cos(phase+t*1.4f)));
        }
    }
}
