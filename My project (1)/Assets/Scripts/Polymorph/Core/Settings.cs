using UnityEngine;
using UnityEngine.InputSystem;

namespace Polymorph
{
    /// <summary>Player options (audio + accessibility), saved in PlayerPrefs.</summary>
    public static class Settings
    {
        public static bool MusicOn = true, SfxOn = true;
        public static float MusicVol = 0.45f, SfxVol = 0.8f;
        public static float Shake = 1f;               // 0..1 screen-shake strength
        public static bool Flashing = true;           // pulses / blinking warnings
        public static int DamageNumbers = 1;          // 0 off, 1 minimal (merged, full hits only), 2 full
        public static int UiSize = 0;                 // -1 smaller, 0 auto, +1 larger
        public static int Palette = 0;                // see Aff.PaletteNames
        public static float VfxOpacity = 1f;          // player projectiles + effects (0.3..1)
        public static bool Assist = false;            // Hades-style: damage resistance grows each death
        public static int AssistDeaths = 0;
        /// <summary>Damage taken multiplier from assist mode: 20% resist, +2% per death, max 80%.</summary>
        public static float AssistMul => Assist ? 1f - Mathf.Min(0.8f, 0.2f + 0.02f * AssistDeaths) : 1f;

        // ---- rebindable keyboard controls (arrow keys always work for movement too) ----
        public static readonly string[] ActionNames = { "MOVE UP", "MOVE DOWN", "MOVE LEFT", "MOVE RIGHT", "BLADE", "ARCANE", "RANGER", "PREV FORM", "NEXT FORM", "SPECIAL", "OVERDRIVE", "PAUSE" };
        public const int Up = 0, Down = 1, Left = 2, Right = 3, Form1 = 4, Form2 = 5, Form3 = 6, PrevForm = 7, NextForm = 8, Special = 9, Overdrive = 10, Pause = 11;
        static readonly Key[] DefaultKeys = { Key.W, Key.S, Key.A, Key.D, Key.Digit1, Key.Digit2, Key.Digit3, Key.Q, Key.E, Key.Space, Key.R, Key.P };
        public static readonly Key[] Keys = (Key[])DefaultKeys.Clone();
        public static void ResetKeys() { for (int i = 0; i < Keys.Length; i++) Keys[i] = DefaultKeys[i]; Save(); }
        public static string KeyName(int action) => Keys[action].ToString().Replace("Digit", "").ToUpper();

        static bool loaded;
        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            MusicOn = PlayerPrefs.GetInt("opt_music_on", 1) == 1;
            SfxOn = PlayerPrefs.GetInt("opt_sfx_on", 1) == 1;
            MusicVol = PlayerPrefs.GetFloat("opt_music_vol", 0.45f);
            SfxVol = PlayerPrefs.GetFloat("opt_sfx_vol", 0.8f);
            Shake = PlayerPrefs.GetFloat("opt_shake", 1f);
            Flashing = PlayerPrefs.GetInt("opt_flash", 1) == 1;
            DamageNumbers = PlayerPrefs.GetInt("opt_dmgnum", 1);
            UiSize = PlayerPrefs.GetInt("opt_uisize", 0);
            Palette = PlayerPrefs.GetInt("opt_palette", 0);
            VfxOpacity = PlayerPrefs.GetFloat("opt_vfx", 1f);
            Assist = PlayerPrefs.GetInt("opt_assist", 0) == 1;
            AssistDeaths = PlayerPrefs.GetInt("opt_assist_deaths", 0);
            for (int i = 0; i < Keys.Length; i++) Keys[i] = (Key)PlayerPrefs.GetInt("key_" + i, (int)DefaultKeys[i]);
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("opt_music_on", MusicOn ? 1 : 0);
            PlayerPrefs.SetInt("opt_sfx_on", SfxOn ? 1 : 0);
            PlayerPrefs.SetFloat("opt_music_vol", MusicVol);
            PlayerPrefs.SetFloat("opt_sfx_vol", SfxVol);
            PlayerPrefs.SetFloat("opt_shake", Shake);
            PlayerPrefs.SetInt("opt_flash", Flashing ? 1 : 0);
            PlayerPrefs.SetInt("opt_dmgnum", DamageNumbers);
            PlayerPrefs.SetInt("opt_uisize", UiSize);
            PlayerPrefs.SetInt("opt_palette", Palette);
            PlayerPrefs.SetFloat("opt_vfx", VfxOpacity);
            PlayerPrefs.SetInt("opt_assist", Assist ? 1 : 0);
            PlayerPrefs.SetInt("opt_assist_deaths", AssistDeaths);
            for (int i = 0; i < Keys.Length; i++) PlayerPrefs.SetInt("key_" + i, (int)Keys[i]);
            PlayerPrefs.Save();
            Audio.ApplyVolume();
        }

        public static void ToggleMusic() { MusicOn = !MusicOn; Save(); }
        public static void ToggleSfx() { SfxOn = !SfxOn; Save(); }
    }
}
