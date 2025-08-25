using System;
using HarmonyLib;
using UnityModManagerNet;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Reflection.Emit;
using Mono.Cecil.Cil;
using System.Linq;
using System.Security.Policy;
using System.Reflection;

namespace MoreMusicalNotes
{
    [HarmonyPatch(typeof(SoundGenerator))]
    [HarmonyPatch("PlayCommonSfx")]
    class PlayCommonSfxPatch
    {
        public static bool Prefix(SoundGenerator __instance, int __result, int audio_clip_index, Vector3 transform_position, float max_vol, float pan_level, float pitch_level, float initial_delay)
        {
            //_common_sfx的长度为250，这里用300开始的编号编号自定义新音频
            if (audio_clip_index < 250) 
                return true;

            AudioSource[] audioSources = Main.fi_audio_sources.GetValue(__instance) as AudioSource[];
            int audio_index = (int)Main.fi_audio_index.GetValue(__instance);

            AudioSource audioSource = audioSources[audio_index];
            audioSource.transform.position = transform_position;
            audioSource.spatialBlend = pan_level;
            audioSource.pitch = pitch_level;
            float num = max_vol * SoundGenerator.ALL_SFX_VOL;
            audioSource.volume = num;

            audioSource.PlayOneShot(Main.snd_music_notes[audio_clip_index - 300], num);

            Main.fi_audio_index.SetValue(__instance, audio_index + 1);
            if (audio_index + 1 >= 30)  //audio_sources的长度为30
            {
                Main.fi_audio_index.SetValue(__instance, 0);
            }
            __result = audio_index;

            return false;
        }
    }

    [HarmonyPatch(typeof(ItemGenerator))]
    [HarmonyPatch("EmitMusicalNote")]
    class EmitMusicalNotePatch
    {
        public static void Postfix(ItemGenerator __instance, Vector3 emit_position, char musical_note, float vol, float pan, float pitch, bool whistle_it, bool is_spheralis, bool is_music_box)
        {
            switch(musical_note)
            {
                case 'U':
                case 'D':
                case 'L':
                case 'R':
                case 'N':
                    return;
            }
            Vector3 new_velocity = global::GL.M_AngleToVector2(70f + 40f * UnityEngine.Random.value, 8f + 4f * UnityEngine.Random.value);
            float new_goal_size = (!is_spheralis) ? 1f : 1.25f;
            if (whistle_it || is_music_box)
            {
                UnityModManager.Logger.Log("Warning: Unexpected situation!");
                return;
            }
            if (!is_spheralis)
                PT2.sound_g.PlayCommonSfx(musical_note - '0' + 300, emit_position, vol, pan, pitch, 0f);
            else
                PT2.sound_g.PlayCommonSfx(musical_note - '0' + 304, emit_position, vol, pan, pitch, 0f);
            int symbol_ind = musical_note - '0' + 94;
            __instance.DisplaySymbol(emit_position, (DamageNumberLogic.SYMBOL)symbol_ind, DamageNumberLogic.DISPLAY_STYLE.HOVER, null).MOD_SetGoalScaleSize(new_goal_size).MOD_SetNewVelocity(new_velocity);
        }
    }

    [HarmonyPatch(typeof(DamageNumberLogic))]
    [HarmonyPatch("DisplaySymbol")]
    class DisplaySymbolPatch
    {
        public static void Prefix(out int __state, ref DamageNumberLogic.SYMBOL symbol)
        {
            __state = 0;
            if ((int)symbol >= 94 && (int)symbol <= 97)
            {
                __state = (int)symbol;
                symbol = DamageNumberLogic.SYMBOL.MUSIC_NOTE_E;//赋一个正常值，防止数组越界出错
            }
        }
        public static void Postfix(DamageNumberLogic __instance, int __state, DamageNumberLogic.SYMBOL symbol)
        {
            if (__state == 0)
                return;

            ((Main.fi_left_sprite.GetValue(__instance)) as SpriteRenderer).sprite = Main.spr_music_notes[__state - 94];
        }
    }

    [HarmonyPatch(typeof(GaleLogicOne))]
    [HarmonyPatch("_STATE_OcarinaPlaying")]
    class PlayOcarinaPatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            int i_brfirst = -2;
            var codes = new List<CodeInstruction>(instructions);
            Label label_new = generator.DefineLabel();
            Label label_ret = generator.DefineLabel();

            CodeInstruction code_call_get_position = null;
            CodeInstruction code_call_EmitMusicalNote = null;

            //遍历代码找关键节点
            for (int i = 0; i < codes.Count; i++)
            {
                var code = codes[i];
                if (code.opcode == OpCodes.Callvirt)
                {
                    string oprandstr = code.operand.ToString();
                    //第二个IsControlStickDeadZone后面是目标代码
                    if (oprandstr.Contains("IsControlStickDeadZone"))
                    {
                        if (i_brfirst == -2) 
                            i_brfirst = -1;
                        else if (i_brfirst == -1)
                        {
                            i_brfirst = i;
                        }
                    //两个callvirt不知道应该怎么生成，直接复制原本的吧
                    } else if (code_call_get_position == null && oprandstr.Contains("get_position"))
                    {
                        code_call_get_position = code.Clone();
                    } else if (code_call_EmitMusicalNote == null && oprandstr.Contains("EmitMusicalNote"))
                    {
                        code_call_EmitMusicalNote = code.Clone();
                    }
                //唯一一个brtrue，刚好在返回的位置
                } else if (code.opcode == OpCodes.Brtrue)
                {
                    codes[i-2].labels.Add(label_ret);
                }
            }
            int count = codes.Count;
            codes[i_brfirst + 1].operand = label_new;

            LocalBuilder arr_char = generator.DeclareLocal(typeof(char[]));
            LocalBuilder loc_ind = generator.DeclareLocal(typeof(int));
            Label label_skip1 = generator.DefineLabel();

            CodeInstruction code_skip1 = new CodeInstruction(OpCodes.Ldc_R4, (float)(Math.PI/4));
            code_skip1.labels.Add(label_skip1);

            List<CodeInstruction> new_codes = new List<CodeInstruction>()
            {
                //准备要用的数组
                CodeInstruction.LoadField(typeof(Main), "music_notes"),
                new CodeInstruction(OpCodes.Stloc, arr_char),

                //计算角度（arctan(x, y)）
                new CodeInstruction(OpCodes.Ldarg_0),
                CodeInstruction.LoadField(typeof(GaleLogicOne), "_control"),
                CodeInstruction.LoadField(typeof(ControlAdapter), "UP_DOWN_AXIS"),
                new CodeInstruction(OpCodes.Ldarg_0),
                CodeInstruction.LoadField(typeof(GaleLogicOne), "_control"),
                CodeInstruction.LoadField(typeof(ControlAdapter), "LEFT_RIGHT_AXIS"),
                CodeInstruction.Call(() => Mathf.Atan2(default, default)),
                new CodeInstruction(OpCodes.Ldc_R4, (float)Math.PI/8),
                new CodeInstruction(OpCodes.Add),
                new CodeInstruction(OpCodes.Dup),
                new CodeInstruction(OpCodes.Ldc_R4, (float)0.0),
                new CodeInstruction(OpCodes.Bge, label_skip1),

                    new CodeInstruction(OpCodes.Ldc_R4, (float)(2 * Math.PI)),
                    new CodeInstruction(OpCodes.Add),

                code_skip1, //ldc_r4 4/pi
                new CodeInstruction(OpCodes.Div),
                CodeInstruction.Call(() => Mathf.FloorToInt(default)),
                new CodeInstruction(OpCodes.Stloc, loc_ind),

                //开始调用函数
                CodeInstruction.LoadField(typeof(PT2), "item_gen"),
                new CodeInstruction(OpCodes.Ldarg_0),
                CodeInstruction.LoadField(typeof(GaleLogicOne), "_transform"),
                code_call_get_position,
                 new CodeInstruction(OpCodes.Ldloc, arr_char),
                 new CodeInstruction(OpCodes.Ldloc, loc_ind),
                 new CodeInstruction(OpCodes.Ldelem_I2),
                new CodeInstruction(OpCodes.Ldc_R4, (float)1),
                new CodeInstruction(OpCodes.Ldc_R4, (float)0.0),
                new CodeInstruction(OpCodes.Ldloc_2),
                new CodeInstruction(OpCodes.Ldc_I4_0),
                new CodeInstruction(OpCodes.Ldarg_0),
                CodeInstruction.LoadField(typeof(GaleLogicOne), "DEBUG_PLAYING_FLUTE"),
                new CodeInstruction(OpCodes.Ldc_I4_0),
                new CodeInstruction(OpCodes.Ceq),
                new CodeInstruction(OpCodes.Ldc_I4_0),
                code_call_EmitMusicalNote,
                new CodeInstruction(OpCodes.Ldarg_0),
                 new CodeInstruction(OpCodes.Ldloc, arr_char),
                 new CodeInstruction(OpCodes.Ldloc, loc_ind),
                 new CodeInstruction(OpCodes.Ldelem_I2),
                CodeInstruction.Call(typeof(GaleLogicOne), "_PlayedOcarinaNote"),
                new CodeInstruction(OpCodes.Br, label_ret)
            };
            codes.AddRange(new_codes);
            codes[count].labels.Add(label_new);
            return codes.AsEnumerable();
        }
    }

    [HarmonyPatch(typeof(GaleLogicOne))]
    [HarmonyPatch("_PlayedOcarinaNote")]
    class PlayedOcarinaNotePatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new List<CodeInstruction>(instructions);
            for (int i = 0; i < codes.Count; i++)
            {
                CodeInstruction code = codes[i];
                if (code.opcode == OpCodes.Ldfld)
                {
                    string oprandstr = code.operand.ToString();
                    if (oprandstr.Contains("_songs_library"))
                    {
                        codes[i - 1] = new CodeInstruction(OpCodes.Nop);
                        codes[i] = CodeInstruction.LoadField(typeof(Main), "songs_library");
                    }
                }
            }
            return codes as IEnumerable<CodeInstruction>;
        }
    }

    [HarmonyPatch(typeof(GaleLogicOne))]
    [HarmonyPatch("_PlayedOcarinaSong")]
    class PlayedOcarinaSongPatch
    {
        private static string[] CHN_songnames = new string[] {
            "塞尔达摇篮曲",
            "伊波纳之歌",
            "太阳之歌",
            "萨莉娅之歌",
            "时光曲",
            "风雪壮歌",
            "治愈之歌"
        };
        private static string[] ENG_songnames = new string[] {
            "Zelda's Lullaby",
            "Epona's Song",
            "Sun's Song",
            "Saria's Song",
            "Song of Time",
            "Song of Storms",
            "Song of Healing"
        };
        private static float[] song_length = new float[]
        {
            10f,
            6.5f,
            4f,
            5f,
            10f,
            3f,
            8.5f
        };
        public static bool Prefix(GaleLogicOne __instance, int song_index)
        {
            if (song_index < 6 || song_index > 12)
                return true;

            PT2.screen_covers.HazeScreen("ffffff", 1f, 1f, 8f);
            PT2.sound_g.PlayGlobalCommonSfx(308 + song_index - 6, 1f, 1f, 2);
            float period = song_length[song_index - 6];
            Main.fi_song_freezeout_period.SetValue(__instance, period);
            PT2.sound_g.Ocarina_MuffleTimeout(period);
            if (DB.GAME_LANGUAGE == "CHINESE")
                PT2.display_messages.DisplayMessage(string.Format(DB.TRANSLATE_map["PLAYED_SONG"], CHN_songnames[song_index-6]), DisplayMessagesLogic.MSG_TYPE.GALE_PLUS_STATUS);
            else
                PT2.display_messages.DisplayMessage(string.Format(DB.TRANSLATE_map["PLAYED_SONG"], ENG_songnames[song_index-6]), DisplayMessagesLogic.MSG_TYPE.GALE_PLUS_STATUS);
            Main.fi_time_of_last_song.SetValue(__instance, Time.time);
            Main.mi_GoToState.Invoke(__instance, new object[] { 0x24/*GALE_STATE.OCARINA_FINISHED*/, 0f});
            return false;
        }
    }

    [HarmonyPatch(typeof(SoundGenerator))]
    [HarmonyPatch("PlayGlobalCommonSfx")]
    class PlayGlobalCommonSfxPatch
    {
        public static bool Prefix(SoundGenerator __instance, int audio_clip_index, float volume, float pitch = 1f, int src_index = 0)
        {
            if (audio_clip_index < 250)
                return true;

            AudioSource[] globalAudioSources = Main.fi_global_audio_sources.GetValue(__instance) as AudioSource[];
            globalAudioSources[src_index].pitch = pitch;
            float num = volume * SoundGenerator.ALL_SFX_VOL;
            globalAudioSources[src_index].volume = num;
            globalAudioSources[src_index].PlayOneShot(Main.snd_songs[audio_clip_index - 308], num);
            return false;
        }
    }
}
