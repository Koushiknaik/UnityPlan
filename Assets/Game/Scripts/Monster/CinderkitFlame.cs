using UnityEngine;

// Lifetime, flight and damage are managed by the modular combat system.
[RequireComponent(typeof(SpriteRenderer))]
public sealed class CinderkitFlame : MonoBehaviour
{
    public Sprite[] frames;
    public bool repeat;
    public float duration=.4f;
    SpriteRenderer view;
    float age;

    void OnEnable(){
        view=GetComponent<SpriteRenderer>();
        age=0;
        view.sprite=frames[0];
    }
    void Update(){
        age+=Time.deltaTime;
        float t=age/Mathf.Max(.01f,duration);
        if(repeat)t=Mathf.Repeat(t,1);
        view.sprite=t>=1?null:frames[(int)(t*frames.Length)];
    }
}
