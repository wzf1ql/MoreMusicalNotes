using System;
using UnityModManagerNet;
using UnityEngine;
using HarmonyLib;
using System.IO;
using System.Reflection;

namespace MoreMusicalNotes
{
    public class Main
    {
        static Harmony harmony;

        public static char[] music_notes = new char[] { 'R', '0', 'U', '1', 'L', '2', 'D', '3' };
        public static Sprite[] spr_music_notes;
        public static AudioClip[] snd_music_notes;
        public static AudioClip[] snd_songs;
        public static string[] songs_library = new string[]
        {
            "LDURU",
            "DNUNR",
            "DRUDNR",
            "DNRURURNU",
            "RURNRURU",
            "NRUDDLLD",
            "123123",
            "213213",
            "3R23R2",
            "R31R31",
            "30R30R",
            "0R20R2",
            "13R13R"
        };
        public static FieldInfo fi_audio_sources = typeof(SoundGenerator).GetField("_audio_sources", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.GetField);
        public static FieldInfo fi_global_audio_sources = typeof(SoundGenerator).GetField("_global_audio_sources", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.GetField);
        public static FieldInfo fi_audio_index = typeof(SoundGenerator).GetField("_audio_index", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.GetField);
        public static FieldInfo fi_left_sprite = typeof(DamageNumberLogic).GetField("_left_sprite", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.GetField);
        public static FieldInfo fi_song_freezeout_period = typeof(GaleLogicOne).GetField("_song_freezeout_period", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.GetField);
        public static FieldInfo fi_time_of_last_song = typeof(GaleLogicOne).GetField("_time_of_last_song", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.GetField);
        public static MethodInfo mi_GoToState = typeof(GaleLogicOne).GetMethod("_GoToState", BindingFlags.Instance | BindingFlags.NonPublic);

        static bool Load(UnityModManager.ModEntry modEntry)
        {
            harmony = new Harmony(modEntry.Info.Id);
            modEntry.OnToggle = OnToggle;

            //加载图片
            Texture2D tx_music_notes = Helper.LoadTexture(Path.Combine(modEntry.Path, "sprites\\music_notes.png"));
            tx_music_notes.filterMode = FilterMode.Point;
            spr_music_notes = new Sprite[4];
            spr_music_notes[0] = Sprite.Create(tx_music_notes, new Rect(0, 0, 12, 12), new Vector2(0.5f, 0.5f), 16f);
            spr_music_notes[1] = Sprite.Create(tx_music_notes, new Rect(13, 0, 12, 12), new Vector2(0.5f, 0.5f), 16f);
            spr_music_notes[2] = Sprite.Create(tx_music_notes, new Rect(26, 0, 12, 12), new Vector2(0.5f, 0.5f), 16f);
            spr_music_notes[3] = Sprite.Create(tx_music_notes, new Rect(39, 0, 12, 12), new Vector2(0.5f, 0.5f), 16f);

            //加载音效
            snd_music_notes = new AudioClip[8];
            snd_music_notes[0] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\flute_g1.ogg"));
            snd_music_notes[1] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\flute_e2.ogg"));
            snd_music_notes[2] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\flute_g2.ogg"));
            snd_music_notes[3] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\flute_d1.ogg"));
            snd_music_notes[4] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\spheralis_g.ogg"));
            snd_music_notes[5] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\spheralis_e2.ogg"));
            snd_music_notes[6] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\spheralis_g2.ogg"));
            snd_music_notes[7] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\spheralis_d.ogg"));

            //加载歌曲音效
            snd_songs = new AudioClip[7];
            snd_songs[0] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\Zelda.ogg"));
            snd_songs[1] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\Epona.ogg"));
            snd_songs[2] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\Sun.ogg"));
            snd_songs[3] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\Saria.ogg"));
            snd_songs[4] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\Time.ogg"));
            snd_songs[5] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\Storms.ogg"));
            snd_songs[6] = Helper.WWWLoadClip(Path.Combine(modEntry.Path, "sounds\\Healing.ogg"));
            return true;
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            if (value)
            {
                harmony.PatchAll();
            } else
            {
                harmony.UnpatchAll();
            }
            DB.ReloadGameData();
            return true;
        }


    }
}
