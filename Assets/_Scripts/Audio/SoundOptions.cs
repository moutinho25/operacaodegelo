using UnityEngine;

// Volúmenes elegidos por el jugador en Opções. Se recuerdan entre partidas (PlayerPrefs).
// GameAudio multiplica sus volúmenes del Inspector por estos.
public static class SoundOptions
{
    private const float DefaultMusic = 0.1f;   // volumen de la música la primera vez que se juega (10 %)
    // Clave nueva al cambiar el valor por defecto, para que lo guardado antes no lo tape
    private const string MusicKey = "degelo_vol_musica_2";
    private const string SfxKey = "degelo_vol_sons";
    private const string MusicOnKey = "degelo_musica_on";

    private static bool loaded;
    private static float music = DefaultMusic, sfx = 1f;
    private static bool musicOn = true;

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        music = PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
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
