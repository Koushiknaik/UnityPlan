using System.Collections.Generic;
using UnityEngine;

public sealed class VillageMarketData : ScriptableObject
{
    [System.Serializable]
    public class Offer
    {
        public ItemData item;
        [Min(1)] public int price;
    }

    [System.Serializable]
    public class Vein
    {
        [Tooltip("Stable save ID. Keep this unchanged when moving a vein.")]
        public string key;
        public Vector2 point;
        [Min(0)] public int mineral;
        [Min(1)] public int seconds;
    }

    public Sprite stall;
    public Vector2 location;
    public Offer[] goods, minerals;
    public Vein[] veins;
    public GameObject stone, dust, blue, green, red, gold, blast, flame, splash;
    static VillageMarketData cached;
    static readonly List<GameObject> active = new List<GameObject>();

    public static VillageMarketData Current
    {
        get
        {
            if (!cached) cached = Resources.Load<VillageMarketData>("VillageMarketData");
            return cached;
        }
    }

    public static void Impact(MonsterSkillData skill, Vector2 at)
    {
        if (!skill) return;
        var fx = Current;
        if (!fx) return;
        switch (skill.skillID)
        {
            case "slime_bodyslam": Burst(fx.splash, at, .42f); break;
            case "bubble_shot": Burst(fx.blue, at, .35f); break;
            case "slime_water_burst": Burst(fx.splash, at, .82f); break;
            case "healing_droplet": Burst(fx.green, at, .6f); break;
            case "slime_aqua_barrier": Burst(fx.blue, at, .72f); break;
            case "golem_ground_throw": Burst(fx.stone, at, .45f); break;
            case "golem_rock_smash": Burst(fx.dust, at, .85f); break;
            case "golem_stone_armor": Burst(fx.gold, at, .65f); break;
            case "golem_stone_eruption":
                Burst(fx.stone, at, .9f);
                Burst(fx.dust, at, 1.15f);
                break;
            case "cinderkit_ember_fang": Burst(fx.flame, at, .45f); break;
            case "cinderkit_flare_bolt": Burst(fx.blast, at, .46f); break;
            case "cinderkit_cinder_veil": Burst(fx.red, at, .72f); break;
            case "cinderkit_wildfire_ring":
                Burst(fx.blast, at, .83f);
                Burst(fx.gold, at, 1f);
                break;
        }
    }

    // Isolate pack behaviours (camera shake, audio and lights) from gameplay.
    public static void Burst(GameObject prefab, Vector2 at, float size)
    {
        if (!prefab) return;
        active.RemoveAll(o => !o);
        if (active.Count >= 12) return;
        var root = new GameObject("Accent " + prefab.name);
        active.Add(root);
        Destroy(root, 2.2f);
        root.SetActive(false);
        root.transform.position = at;
        root.transform.localScale = Vector3.one * size;
        var instance = Instantiate(prefab, root.transform, false);
        instance.transform.localPosition = Vector3.zero;
        foreach (var component in instance.GetComponentsInChildren<Behaviour>(true))
            if (component) component.enabled = false;
        foreach (var hit in instance.GetComponentsInChildren<Collider>(true)) hit.enabled = false;
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sortingLayerName = "Actor";
            renderer.sortingOrder = 24000 + Mathf.Clamp(renderer.sortingOrder, -100, 100);
        }
        foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.loop = false;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = Mathf.Min(main.maxParticles, 96);
        }
        instance.SetActive(true);
        root.SetActive(true);
        foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>())
            if (!ps.isPlaying && !ps.transform.parent.GetComponentInParent<ParticleSystem>())
                ps.Play(true);
    }
}
