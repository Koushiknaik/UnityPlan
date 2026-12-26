using UnityEngine;

namespace Era.Hud
{
    public sealed class TamerMenuArt : ScriptableObject
    {
        public Sprite royal, inset, action, choice, accept, danger, gear, scroll;
        public Sprite socket, thumb, cell, gleam, menu, settings, journalTitle, leave;
        public AudioClip preview, music;
        public Sprite[] adventurer, slime, portrait;
        public Sprite cedar;
        public AudioClip stepA, stepB, timberA, timberB, clack, impact, drop, splash, magic, river;

        public void Animate(UnityEngine.UI.Image target,Sprite[] frames,float width,int fps)
        {
            if(!target || frames==null || frames.Length==0) return;
            var frame=frames[(int)(Time.unscaledTime*fps)%frames.Length];
            if(!frame) return;
            target.sprite=frame;
            target.rectTransform.sizeDelta=frames==portrait
                ? new Vector2(width*frame.rect.width/frame.rect.height,width)
                : new Vector2(width,width*frame.rect.height/frame.rect.width);
        }
    }
}
