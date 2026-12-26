using UnityEngine;

namespace Era.Hud
{
    public static class TamerPreferences
    {
        public static float Master => Mathf.Clamp01(PlayerPrefs.GetFloat("Era.Master",1));
        public static bool Muted => PlayerPrefs.GetInt("Era.Muted",0)!=0;
        public static bool Tracker => PlayerPrefs.GetInt("Era.Tracker",1)!=0;
        public static int Frames => PlayerPrefs.GetInt("Era.Fps",0);
        public static float Music => AudioManager.Instance ? AudioManager.Instance.MusicVolume :
            Mathf.Clamp01(PlayerPrefs.GetFloat("MusicVolume",.236f));
        public static float Effects => AudioManager.Instance ? AudioManager.Instance.SFXVolume :
            Mathf.Clamp01(PlayerPrefs.GetFloat("SFXVolume",.8f));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            ApplyMaster();
            if (Frames>0) Application.targetFrameRate=Frames;
        }
        static void ApplyMaster() => AudioListener.volume=Muted?0f:Master;
        public static void SetMaster(float v)
        {
            PlayerPrefs.SetFloat("Era.Master",Mathf.Clamp01(v));
            ApplyMaster();
        }
        public static void SetMusic(float v)
        {
            if (AudioManager.Instance) AudioManager.Instance.SetMusicVolume(v);
            else PlayerPrefs.SetFloat("MusicVolume",Mathf.Clamp01(v));
        }
        public static void SetEffects(float v)
        {
            if (AudioManager.Instance) AudioManager.Instance.SetSFXVolume(v);
            else PlayerPrefs.SetFloat("SFXVolume",Mathf.Clamp01(v));
        }
        public static void SetMute(bool muted)
        {
            PlayerPrefs.SetInt("Era.Muted",muted?1:0);
            ApplyMaster();
        }
        public static void SetTracker(bool visible)
        {
            PlayerPrefs.SetInt("Era.Tracker",visible?1:0);
            var tracker=Object.FindFirstObjectByType<QuestTrackerUI>(FindObjectsInactive.Include);
            if (tracker) tracker.RefreshUI();
        }
        public static void SetFrames(int fps)
        {
            PlayerPrefs.SetInt("Era.Fps",fps);
            Application.targetFrameRate=fps==0?-1:fps;
        }
    }
}
