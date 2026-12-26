using System;
using System.Collections.Generic;
using Era.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Offer = VillageMarketData.Offer;
using Vein = VillageMarketData.Vein;

public sealed class VillageMarket : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    static void Install(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "village_sample") return;
        var root = new GameObject("Lantern Market and mining");
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<VillageMarket>();
    }

    sealed class Site
    {
        public Vector2 point;
        public Vein vein;
        public SpriteRenderer art, glint;
        public float phase;
    }

    readonly List<Site> sites = new List<Site>();
    VillageMarketData data;
    TamerMenuArt art;
    PlayerInventory bag;
    PlayerStats stats;
    PlayerCombat combat;
    PlayerController movement;
    TMP_Text coins, caption, balance, message, toast;
    Button action;
    GameObject modal;
    Transform rows;
    AudioSource audioOut;
    Site nearest, mining;
    Vector2 start;
    float finish, noticeUntil, previousSpeed;
    bool trading, selling;
    int lastGold = -1;
    const float Duration = 1.6f;
    static readonly Color32 Sun = new Color32(255, 219, 133, 255);

    void Start()
    {
        bag = FindFirstObjectByType<PlayerInventory>();
        data = VillageMarketData.Current;
        art = Resources.Load<TamerMenuArt>("TamerMenuArt");
        if (!bag || !data || !art)
        {
            Debug.LogError("Market requires the player inventory, VillageMarketData and TamerMenuArt.");
            enabled = false;
            return;
        }
        stats = bag.GetComponent<PlayerStats>();
        movement = bag.GetComponent<PlayerController>();
        combat = bag.GetComponent<PlayerCombat>();
        var holder = GameObject.Find("Coin Holder");
        if (holder) coins = holder.GetComponentInChildren<TMP_Text>(true);
        audioOut = gameObject.AddComponent<AudioSource>();
        audioOut.playOnAwake = false;
        Spawn(data.stall, data.location, null);
        var keys = new HashSet<string>();
        foreach (var vein in data.veins)
        {
            if (string.IsNullOrEmpty(vein.key) || !keys.Add(vein.key) ||
                vein.mineral < 0 || vein.mineral >= data.minerals.Length ||
                !data.minerals[vein.mineral].item)
            {
                Debug.LogWarning("Invalid or duplicate market vein " + vein.key);
                continue;
            }
            Spawn(data.minerals[vein.mineral].item.icon, vein.point, vein);
        }
        BuildUI();
    }

    void Spawn(Sprite icon, Vector2 point, Vein vein)
    {
        if (!icon) return;
        bool shop = vein == null;
        var root = new GameObject(shop ? "Lantern Market" : vein.key);
        root.transform.SetParent(transform, false);
        root.transform.position = point;
        var sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = icon;
        sr.sortingLayerName = "Actor";
        sr.sortingOrder = Mathf.RoundToInt(-point.y * 100);
        float size = shop ? 3.4f : 1.38f;
        root.transform.localScale = Vector3.one * (size / icon.bounds.size.x);
        root.transform.position += Vector3.up * (size * .36f);
        var star = new GameObject("Glint").AddComponent<SpriteRenderer>();
        star.transform.SetParent(root.transform, false);
        star.sprite = art.gleam;
        star.sortingLayerName = sr.sortingLayerName;
        star.sortingOrder = sr.sortingOrder + 1;
        star.transform.localPosition = new Vector3(-.18f, .45f, 0);
        sites.Add(new Site { point = point, vein = vein, art = sr, glint = star, phase = point.x * .7f });
    }

    bool CanAct()
    {
        return bag && Time.timeScale > 0 && (!stats || !stats.IsDead) &&
            (!movement || movement.isActiveAndEnabled) && (!combat || !combat.IsAttacking) &&
            (!DialogueUI.Instance || !DialogueUI.Instance.IsOpen) &&
            (!ScreenTransition.Instance || !ScreenTransition.Instance.IsTransitioning);
    }

    RectTransform marketCard;
    Rect marketSafe;
    Vector2 marketSize;
    void Update()
    {
        if (!bag) { Close(); return; }
        if (coins && lastGold != bag.Market.gold)
        {
            lastGold = bag.Market.gold;
            coins.text = lastGold.ToString("N0");
        }
        if (trading)
        {
            if (marketCard && (marketSafe!=Screen.safeArea || marketSize!=((RectTransform)modal.transform).rect.size))
            {
                marketSafe=Screen.safeArea;
                marketSize=((RectTransform)modal.transform).rect.size;
                TamerScreenLayout.FitWindow(marketCard,Vector2.zero,92);
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
            return;
        }
        toast.gameObject.SetActive(Time.time < noticeUntil);
        Vector2 player = bag.transform.position;
        nearest = null;
        float best = 2.45f;
        long now = DateTime.UtcNow.Ticks;
        var timers = bag.Market.veins;
        timers.RemoveAll(t => t == null || t.readyUtc <= now);
        foreach (var site in sites)
        {
            bool ready = true;
            if (site.vein != null)
                foreach (var timer in timers)
                    if (timer.key == site.vein.key) { ready = false; break; }
            site.art.color = ready ? Color.white : new Color(.35f, .38f, .42f, .6f);
            site.glint.enabled = ready;
            if (ready && site.glint.sprite)
            {
                float pulse = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time * 2 + site.phase)), 6);
                site.glint.transform.localScale = Vector3.one * (.48f * pulse / site.glint.sprite.bounds.size.x);
            }
            float d = Vector2.Distance(player, site.point);
            if (!ready || d >= best) continue;
            nearest = site;
            best = d;
        }
        if (!CanAct()) nearest = null;
        if (mining != null && (nearest != mining || Vector2.Distance(start, player) > .4f))
        {
            mining = null;
            Notice("Mining interrupted");
        }
        action.gameObject.SetActive(nearest != null);
        if (nearest == null) return;
        if (mining != null)
        {
            float progress = 1 - (finish - Time.time) / Duration;
            caption.text = "Mining   " + Mathf.FloorToInt(100 * Mathf.Clamp01(progress)) + "%";
            if (Time.time >= finish) Collect();
            return;
        }
        caption.text = nearest.vein == null ? "Open market" : "Mine " + data.minerals[nearest.vein.mineral].item.itemName;
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) Interact();
    }

    void Interact()
    {
        if (nearest == null || mining != null || !CanAct()) return;
        if (nearest.vein == null)
        {
            previousSpeed = Time.timeScale;
            trading = true;
            Time.timeScale = 0;
            modal.SetActive(true);
            action.gameObject.SetActive(false);
            toast.gameObject.SetActive(false);
            Switch(false);
            AudioManager.Instance?.PlaySound(SoundType.PanelOpen);
            return;
        }
        mining = nearest;
        start = bag.transform.position;
        finish = Time.time + Duration;
        if (art.clack) audioOut.PlayOneShot(art.clack, .5f * TamerPreferences.Effects);
        VillageMarketData.Burst(data.dust, mining.point, .45f);
    }

    void Collect()
    {
        var site = mining;
        mining = nearest = null;
        action.gameObject.SetActive(false);
        var vein = site.vein;
        var item = data.minerals[vein.mineral].item;
        var timer = new VeinTimer { key = vein.key,
            readyUtc = DateTime.UtcNow.AddSeconds(Mathf.Max(1, vein.seconds)).Ticks };
        var timers = bag.Market.veins;
        // Inventory listeners may capture the save during AddItem.
        timers.Add(timer);
        if (!bag.AddItem(item, 1))
        {
            timers.Remove(timer);
            Notice("Pack full. Make space to mine.");
            return;
        }
        Notice("+1 " + item.itemName + "   ·   Sell at Lantern Market");
        if (art.impact) audioOut.PlayOneShot(art.impact, .55f * TamerPreferences.Effects);
        VillageMarketData.Burst(data.stone, site.point, .55f);
        VillageMarketData.Burst(data.gold, site.point, .45f);
    }

    void Notice(string value)
    {
        toast.text = value;
        noticeUntil = Time.time + 2.4f;
    }

    void Switch(bool sell)
    {
        selling = sell;
        Refresh(sell ? "Trade minerals for gold" : "Choose an item to buy");
    }

    void Refresh(string info)
    {
        message.text = info;
        balance.text = bag.Market.gold.ToString("N0") + " gold";
        foreach (Transform child in rows)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        var offers = selling ? data.minerals : data.goods;
        for (int i = 0; i < offers.Length; i++)
        {
            var offer = offers[i];
            if (!offer.item || offer.price <= 0) continue;
            float x = (i - (offers.Length - 1) * .5f) * 262;
            Transform tile = Panel(rows, "Offer", art.inset, x, 0, 250, 365).transform;
            Panel(tile, "Icon", offer.item.icon, 0, 87, 138, 138);
            Label(tile, offer.item.itemName, 0, -5, 222, 51, 27, Sun);
            Label(tile, "Owned  " + bag.GetItemCount(offer.item), 0, -53, 215, 43, 24, Color.white);
            Tap(tile, (selling ? "Sell  " : "Buy  ") + offer.price + " g", art.accept,
                0, -116, 210, 75, () => Trade(offer));
        }
    }

    void Trade(Offer offer)
    {
        if (!trading || !offer.item || offer.price <= 0) return;
        var wallet = bag.Market;
        if (selling && bag.GetItemCount(offer.item) < 1)
        {
            message.text = "Mine this mineral first";
            return;
        }
        if (!selling && wallet.gold < offer.price)
        {
            message.text = "Not enough gold. Sell ore to earn more.";
            return;
        }
        if (selling && wallet.gold > int.MaxValue - offer.price)
        {
            message.text = "Gold limit reached";
            return;
        }
        int old = wallet.gold;
        wallet.gold += selling ? offer.price : -offer.price;
        bool success = selling ? bag.RemoveItem(offer.item, 1) : bag.AddItem(offer.item, 1);
        if (!success)
        {
            wallet.gold = old;
            message.text = selling ? "No ore available" : "Pack full";
            return;
        }
        Refresh((selling ? "Sold " : "Bought ") + offer.item.itemName);
    }

    void Close()
    {
        if (!trading) return;
        trading = false;
        if (modal) modal.SetActive(false);
        Time.timeScale = previousSpeed;
        AudioManager.Instance?.PlaySound(SoundType.PanelClose);
    }

    void OnDisable() => Close();

    void BuildUI()
    {
        var canvas = new GameObject("Trade HUD", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30500;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        action = Tap(canvas.transform, "Mine", art.action, 0, -315, 395, 102, Interact);
        caption = action.GetComponentInChildren<TMP_Text>();
        action.gameObject.SetActive(false);
        toast = Label(canvas.transform, "", 0, -222, 810, 66, 29, Sun);
        var shade = Panel(canvas.transform, "Shop", null, 0, 0, 0, 0);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.raycastTarget = true;
        shade.color = new Color(.02f, .04f, .09f, .78f);
        modal = shade.gameObject;
        Transform card = Panel(shade.transform, "Lantern Market", art.royal, 0, 0, 1210, 790).transform;
        marketCard=(RectTransform)card;
        Label(card, "Lantern Market", 0, 301, 484, 80, 48, Sun);
        balance = Label(card, "", -401, 297, 260, 65, 32, Sun);
        Tap(card, "Close", art.action, 433, 297, 174, 70, Close);
        Tap(card, "Buy supplies", art.action, -157, 206, 290, 78, () => Switch(false));
        Tap(card, "Sell ore", art.choice, 157, 206, 290, 78, () => Switch(true));
        rows = Box(card, "Stock", 0, -36, 1080, 370);
        message = Label(card, "", 0, -282, 960, 62, 31, Sun);
        modal.SetActive(false);
    }

    static RectTransform Box(Transform parent, string title, float x, float y, float w, float h)
    {
        var box = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(parent, false);
        box.sizeDelta = new Vector2(w, h);
        box.anchoredPosition = new Vector2(x, y);
        return box;
    }

    static Image Panel(Transform parent, string title, Sprite sprite, float x, float y, float w, float h)
    {
        var image = Box(parent, title, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        if (sprite && sprite.border.sqrMagnitude > 0) image.type = Image.Type.Sliced;
        else image.preserveAspect = sprite != null;
        return image;
    }

    static TMP_Text Label(Transform parent, string value, float x, float y, float w, float h, float size, Color ink)
    {
        var label = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = value;
        label.color = ink;
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.fontSizeMin = 17;
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.outlineWidth = .18f;
        label.outlineColor = new Color32(20, 14, 22, 255);
        return label;
    }

    Button Tap(Transform parent, string value, Sprite sprite, float x, float y, float w, float h, Action callback)
    {
        var face = Panel(parent, value, sprite, x, y, w, h);
        face.raycastTarget = true;
        var button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlaySound(SoundType.UIButton);
            callback();
        });
        var label=Label(face.transform, value, 0, 0, w * .84f, h * .7f, 28,
            sprite==art.accept ? new Color32(59,32,12,255) : Color.white);
        label.textWrappingMode=TextWrappingModes.NoWrap;
        return button;
    }
}
