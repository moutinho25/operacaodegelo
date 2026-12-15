using UnityEngine;

// Volúmenes elegidos por el jugador en Opções. Se recuerdan entre partidas (PlayerPrefs).
// GameAudio multiplica sus volúmenes del Inspector por estos.
public static class SoundOptions
{
    private const string MusicKey = "degelo_vol_musica";
    private const string SfxKey = "degelo_vol_sons";
    private const string MusicOnKey = "degelo_musica_on";

    private static bool loaded;
    private static float music = 1f, sfx = 1f;
    private static bool musicOn = true;

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        music = PlayerPrefs.GetFloat(MusicKey, 1f);
        sfx = PlayerPrefs.GetFloat(SfxKey, 1f);
        musicOn = PlayerPrefs.GetInt(MusicOnKey, 1) == 1;
    }

    public static float MusicVolume
    {
        get { EnsureLoaded(); return music; }
        set { EnsureLoaded(); music = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, music); }
    }

    public static float SfxVolume
    {
        get { EnsureLoaded(); return sfx; }
        set { EnsureLoaded(); sfx = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, sfx); }
    }

    public static bool MusicOn
    {
        get { EnsureLoaded(); return musicOn; }
        set { EnsureLoaded(); musicOn = value; PlayerPrefs.SetInt(MusicOnKey, value ? 1 : 0); }
    }

    // Lo que usa GameAudio: 0 si la música está parada
    public static float EffectiveMusic => MusicOn ? MusicVolume : 0f;
}
