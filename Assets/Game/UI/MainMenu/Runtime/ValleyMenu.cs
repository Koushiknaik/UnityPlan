using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Era.Hud;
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

    TamerMenuArt art;
    Image hero, pet;
    AudioSource click;

    Image Actor(string label,float x,float h)
    {
        var go=new GameObject(label,typeof(RectTransform),typeof(Image));
        go.layer=gameObject.layer;
        var actor=go.GetComponent<Image>();
        actor.raycastTarget=false;
        actor.preserveAspect=true;
        var rt=actor.rectTransform;
        rt.SetParent(backdrop,false);
        rt.anchorMin=rt.anchorMax=new Vector2(x,.196f);
        rt.pivot=new Vector2(.5f,0);
        rt.sizeDelta=new Vector2(h,h);
        return actor;
    }

    void Style(Transform parent,string path,Sprite face,string caption,bool dark=false)
    {
        var child=parent.Find(path);
        if(!child || !face) return;
        var img=child.GetComponent<Image>();
        if(!img) return;
        img.sprite=face;
        img.type=Image.Type.Sliced;
        var label=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));
        label.layer=gameObject.layer;
        var tmp=label.GetComponent<TextMeshProUGUI>();
        tmp.rectTransform.SetParent(child,false);
        tmp.rectTransform.anchorMin=Vector2.zero;
        tmp.rectTransform.anchorMax=Vector2.one;
        tmp.rectTransform.offsetMin=new Vector2(24,8);
        tmp.rectTransform.offsetMax=new Vector2(-24,-8);
        tmp.text=caption;
        tmp.alignment=TextAlignmentOptions.Center;
        tmp.color=dark?new Color32(60,29,16,255):new Color32(255,244,211,255);
        tmp.fontStyle=FontStyles.Bold;
        tmp.characterSpacing=4;
        tmp.fontSizeMax=36;
        tmp.fontSizeMin=19;
        tmp.enableAutoSizing=true;
        tmp.raycastTarget=false;
    }

    void PromptLine(string message,float y,float size,Color color)
    {
        var go=new GameObject("Confirmation text",typeof(RectTransform),typeof(TextMeshProUGUI));
        go.layer=gameObject.layer;
        var label=go.GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(prompt,false);
        label.rectTransform.anchoredPosition=new Vector2(0,y);
        label.rectTransform.sizeDelta=new Vector2(880,124);
        label.text=message;
        label.fontSize=size;
        label.color=color;
        label.alignment=TextAlignmentOptions.Center;
        label.raycastTarget=false;
    }

    void Awake()
    {
        art=Resources.Load<TamerMenuArt>("TamerMenuArt");
        if(art)
        {
            hero=Actor("Adventurer",.665f,450);
            pet=Actor("Slime",.786f,132);
            Style(actions,"New Demo",art.accept,"NEW DEMO",true);
            Style(actions,"Continue Demo",art.choice,"CONTINUE DEMO");
            Style(actions,"Quit",art.action,"QUIT");
            var box=prompt.GetComponent<Image>();
            box.sprite=art.royal;
            box.type=Image.Type.Sliced;
            PromptLine("Start a new adventure?",142,54,new Color32(255,221,148,255));
            PromptLine("Your current save will be archived.\nContinue Demo will use your new adventure.",14,34,Color.white);
            Style(prompt,"Cancel",art.action,"CANCEL");
            Style(prompt,"Start",art.accept,"START",true);
            click=gameObject.AddComponent<AudioSource>();
            foreach(var b in GetComponentsInChildren<Button>(true))
                b.onClick.AddListener(()=> {
                    if(art.clack) click.PlayOneShot(art.clack,.27f*TamerPreferences.Effects);
                });
        }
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
        float aspect=1672f/941f;
        float width = Mathf.Max(size.x, size.y*aspect);
        backdrop.sizeDelta = new Vector2(width,width/aspect);
        // Keep the companions visible on wide screens.
        backdrop.anchoredPosition = Vector2.up * (backdrop.sizeDelta.y-size.y)*.04f;
        float inset = safe.xMin*size.x/Mathf.Max(1,Screen.width);
        float scale = Mathf.Min(size.y/1080f, (size.x-inset)/1920f);
        actions.localScale = Vector3.one * scale;
        actions.anchoredPosition = new Vector2(inset+(size.x-inset)*.221f,0);
        prompt.localScale = Vector3.one*Mathf.Min(1,size.x*.92f/1000f);
    }

    void LateUpdate()
    {
        if (safe!=Screen.safeArea || size!=canvasRect.rect.size) Fit();
        if(art)
        {
            float h=Mathf.Min(backdrop.rect.height,canvasRect.rect.height*1.24f);
            art.Animate(hero,art.adventurer,h*.415f,8);
            art.Animate(pet,art.slime,h*.12f,6);
        }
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
