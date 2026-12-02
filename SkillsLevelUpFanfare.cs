using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.TalentPace
{
    /// <summary>
    /// Custom ding + sparkle when SkillsReworked grants whole Level(s) from XP (AddXp).
    /// Catches kill XP and passive-skill trickle; vanilla head sparkles still come from OnSkillLevelup on direct Level XP.
    /// </summary>
    internal static class SkillsLevelUpFanfare
    {
        internal const string ConfigSection = "Skills Reworked UI";

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> AnnounceLevelUpInYellChat;
        internal static ConfigEntry<bool> ShowTestButton;

        const string DingResource = "Cjayride.TalentPace.ding.wav";
        static readonly string[] SparklePrefabs =
        {
            "vfx_Potion_health_medium",
            "vfx_Heal",
            "vfx_Potion_health_small",
        };
        const float SparkleLifetime = 4f;

        static bool s_patched;
        static bool s_sfxPatchDone;
        static int s_sfxSuppress;
        static FieldInfo s_zsfxClips;
        static UnityEngine.Object s_ding;
        static bool s_dingFailed;
        static MethodInfo s_playClipAtPoint;
        static Type s_addXpType;
        static MethodInfo s_addXp;
        static FieldInfo s_skillsPlayer;
        static MethodInfo s_getSrLevel;
        static MethodInfo s_getSrLevelFromSkills;
        static MethodInfo s_apiGetLevel;
        static MethodInfo s_chatUpdate;
        static MethodInfo s_chatAddShoutByName;
        static MethodInfo s_audioSourceStop;
        static PropertyInfo s_audioMute;
        static PropertyInfo s_audioVolume;

        internal static void Bind(ConfigFile config)
        {
            Enabled = config.Bind(
                ConfigSection,
                "Play level up sound and VFX",
                true,
                "When SkillsReworked is installed, plays a short ding and a sparkle burst on the local player each time their SkillsReworked Level increases from earned XP.");
            AnnounceLevelUpInYellChat = config.Bind(
                ConfigSection,
                "Yell in chat on level up",
                true,
                "When SkillsReworked Level increases, sends a /y (shout) chat line: \"has reached level N!\" (your name is added by the game).");
            ShowTestButton = config.Bind(
                ConfigSection,
                "Show level up fanfare test button",
                false,
                "Dev helper: Talent Tree button to preview level-up ding, VFX, and yell chat. Default off; set true to test.");
        }

        internal static bool ShowTestButtonOn =>
            ShowTestButton != null && ShowTestButton.Value && SR.Type("SkillsReworked.Systems.Progression.LevelProgressionService") != null;

        internal static void TryPlayTest()
        {
            Player player = Player.m_localPlayer;
            if (player == null)
            {
                return;
            }

            if (!IsOn() && !ChatAnnounceOn())
            {
                player.Message(MessageHud.MessageType.TopLeft, "Talent Pace: enable level up sound/VFX or yell chat in config.", 0, null);
                return;
            }

            if (IsOn())
            {
                try
                {
                    PlayFor(player);
                }
                catch (Exception ex)
                {
                    Plugin.Log("Talent Pace: fanfare test (sound/VFX) failed: " + ex.Message);
                }
            }

            if (ChatAnnounceOn())
            {
                try
                {
                    SendYellLevelUp(player, preview: true);
                }
                catch (Exception ex)
                {
                    Plugin.Log("Talent Pace: fanfare test (chat) failed: " + ex.Message);
                }
            }
        }

        internal static void Apply(Harmony harmony, Plugin plugin)
        {
            EnsureSfxSuppressPatch(harmony);
            if (!WantsAddXpPatch())
            {
                return;
            }

            if (PatchNow(harmony))
            {
                return;
            }

            plugin.StartCoroutine(RetryPatch(harmony));
        }

        static System.Collections.IEnumerator RetryPatch(Harmony harmony)
        {
            for (int i = 0; i < 60 && !s_patched; i++)
            {
                yield return new WaitForSeconds(1f);
                PatchNow(harmony);
            }

            if (!s_patched)
            {
                Plugin.Log("Talent Pace: SkillsReworked level progression was not found, so level up fanfare is off.");
            }
        }

        static bool PatchNow(Harmony harmony)
        {
            if (s_patched)
            {
                return true;
            }

            s_addXpType = SR.Type("SkillsReworked.Systems.Progression.LevelProgressionService");
            if (s_addXpType == null)
            {
                return false;
            }

            s_addXp = AccessTools.DeclaredMethod(s_addXpType, "AddXp", new[] { typeof(Skills), typeof(float) });
            if (s_addXp == null)
            {
                return false;
            }

            s_skillsPlayer = AccessTools.Field(typeof(Skills), "m_player");
            harmony.Patch(
                s_addXp,
                postfix: new HarmonyMethod(typeof(SkillsLevelUpFanfare), nameof(AfterAddXp)));
            s_patched = true;
            Plugin.Log("Talent Pace: SkillsReworked level up sound and VFX active.");
            return true;
        }

        static void AfterAddXp(Skills __instance, int __result)
        {
            if (__result <= 0 || __instance == null || !WantsAddXpPatch())
            {
                return;
            }

            Player player = s_skillsPlayer == null
                ? null
                : s_skillsPlayer.GetValue(__instance) as Player;
            if (player == null || player != Player.m_localPlayer)
            {
                return;
            }

            if (IsOn())
            {
                try
                {
                    PlayFor(player);
                }
                catch (Exception ex)
                {
                    Plugin.Log("Talent Pace: level up fanfare (sound/VFX) failed: " + ex.Message);
                }
            }

            if (ChatAnnounceOn())
            {
                try
                {
                    int level = QuerySrLevel(player);
                    if (level <= 0)
                    {
                        level = QuerySrLevelFromSkills(__instance);
                    }

                    SendYellLevelUp(player, preview: false, level);
                }
                catch (Exception ex)
                {
                    Plugin.Log("Talent Pace: level up yell chat failed: " + ex.Message);
                }
            }
        }

        static bool WantsAddXpPatch()
        {
            return IsOn() || ChatAnnounceOn();
        }

        internal static bool ChatAnnounceOn()
        {
            return AnnounceLevelUpInYellChat != null && AnnounceLevelUpInYellChat.Value;
        }

        static void EnsureLevelReflection()
        {
            if (s_getSrLevel != null || s_getSrLevelFromSkills != null || s_apiGetLevel != null)
            {
                return;
            }

            Type levelSvc = SR.Type("SkillsReworked.Systems.Progression.LevelSkillService");
            if (levelSvc != null)
            {
                s_getSrLevel = SR.Method(levelSvc, "GetLevel", typeof(Player));
                s_getSrLevelFromSkills = SR.Method(levelSvc, "GetLevel", typeof(Skills));
            }

            Type api = SR.Type("SkillsReworked.Api.SkillsReworkedApi");
            s_apiGetLevel = api == null ? null : SR.Method(api, "GetLevel", typeof(Player));
        }

        static int QuerySrLevel(Player player)
        {
            if (player == null)
            {
                return 0;
            }

            EnsureLevelReflection();

            if (s_getSrLevel != null)
            {
                try
                {
                    return Convert.ToInt32(s_getSrLevel.Invoke(null, new object[] { player }));
                }
                catch (Exception)
                {
                }
            }

            if (s_apiGetLevel != null)
            {
                try
                {
                    return Convert.ToInt32(s_apiGetLevel.Invoke(null, new object[] { player }));
                }
                catch (Exception)
                {
                }
            }

            return QuerySrLevelFromSkills(player.GetSkills());
        }

        static int QuerySrLevelFromSkills(Skills skills)
        {
            if (skills == null)
            {
                return 0;
            }

            EnsureLevelReflection();
            if (s_getSrLevelFromSkills != null)
            {
                try
                {
                    return Convert.ToInt32(s_getSrLevelFromSkills.Invoke(null, new object[] { skills }));
                }
                catch (Exception)
                {
                }
            }

            return 0;
        }

        static void SendYellLevelUp(Player player, bool preview, int levelHint = -1)
        {
            if (player == null || Chat.instance == null)
            {
                return;
            }

            int level = levelHint >= 0 ? levelHint : QuerySrLevel(player);
            if (level <= 0)
            {
                level = QuerySrLevelFromSkills(player.GetSkills());
            }

            if (level <= 0 && !preview)
            {
                Plugin.Log("Talent Pace: yell chat skipped (could not read SR level).");
                return;
            }

            string text = preview
                ? "has reached level " + level + "! (preview)"
                : "has reached level " + level + "!";
            PostLocalShoutChat(player, text);
        }

        /// <summary>
        /// Shout-type chat line so SeneaLHudLayout can keep lowercase (patches ToUpper on Terminal.AddString).
        /// Single-string AddString bypasses that and forced ALL CAPS in an earlier build.
        /// </summary>
        static void PostLocalShoutChat(Player player, string text)
        {
            Chat chat = Chat.instance;
            if (chat == null)
            {
                Plugin.Log("Talent Pace: yell chat skipped (Chat.instance is null).");
                return;
            }

            string name = player != null ? player.GetPlayerName() : "Player";
            if (string.IsNullOrEmpty(name))
            {
                name = "Player";
            }

            // On Terminal, not Chat. SeneaLHudLayout patches this overload's ToUpper so shout stays lowercase.
            MethodInfo addShout = s_chatAddShoutByName ??= AccessTools.Method(
                typeof(Terminal),
                "AddString",
                new[] { typeof(string), typeof(string), typeof(Talker.Type), typeof(bool) });
            if (addShout == null)
            {
                Plugin.Log("Talent Pace: yell chat skipped (Terminal.AddString shout overload missing).");
                return;
            }

            addShout.Invoke(chat, new object[] { name, text ?? string.Empty, Talker.Type.Shout, false });
            chat.m_hideTimer = 0f;
            if (chat.m_chatWindow != null)
            {
                chat.m_chatWindow.gameObject.SetActive(true);
            }

            MethodInfo update = s_chatUpdate ??= AccessTools.DeclaredMethod(typeof(Chat), "UpdateChat");
            update?.Invoke(chat, null);
        }

        internal static void PlayFor(Player player)
        {
            if (player == null)
            {
                return;
            }

            PlayDing(player);
            BeginSfxSuppress();
            try
            {
                SpawnSparkle(player);
            }
            finally
            {
                EndSfxSuppress();
            }
        }

        static void EnsureSfxSuppressPatch(Harmony harmony)
        {
            if (s_sfxPatchDone)
            {
                return;
            }

            MethodInfo play = AccessTools.Method(typeof(ZSFX), "Play");
            if (play == null)
            {
                return;
            }

            harmony.Patch(play, prefix: new HarmonyMethod(typeof(SkillsLevelUpFanfare), nameof(BlockZsfxPlayWhileSuppressing)));
            s_sfxPatchDone = true;
        }

        static bool BlockZsfxPlayWhileSuppressing()
        {
            return s_sfxSuppress <= 0;
        }

        static void BeginSfxSuppress()
        {
            s_sfxSuppress++;
        }

        static void EndSfxSuppress()
        {
            if (s_sfxSuppress > 0)
            {
                s_sfxSuppress--;
            }
        }

        internal static bool IsOn()
        {
            return Enabled != null && Enabled.Value;
        }

        static void PlayDing(Player player)
        {
            UnityEngine.Object clip = GetDing();
            if (clip == null || player == null)
            {
                return;
            }

            MethodInfo play = EnsurePlayClipAtPoint();
            if (play == null)
            {
                return;
            }

            Vector3 pos = player.m_head != null ? player.m_head.position : player.transform.position;
            play.Invoke(null, new object[] { clip, pos, 1f });
        }

        static MethodInfo EnsurePlayClipAtPoint()
        {
            if (s_playClipAtPoint != null)
            {
                return s_playClipAtPoint;
            }

            Type audioSource = AccessTools.TypeByName("UnityEngine.AudioSource");
            if (audioSource == null)
            {
                return null;
            }

            s_playClipAtPoint = AccessTools.DeclaredMethod(
                audioSource,
                "PlayClipAtPoint",
                new[] { AccessTools.TypeByName("UnityEngine.AudioClip"), typeof(Vector3), typeof(float) });
            return s_playClipAtPoint;
        }

        static UnityEngine.Object GetDing()
        {
            if (s_ding != null)
            {
                return s_ding;
            }

            if (s_dingFailed)
            {
                return null;
            }

            try
            {
                Assembly assembly = typeof(Plugin).Assembly;
                using (Stream stream = assembly.GetManifestResourceStream(DingResource))
                {
                    if (stream == null)
                    {
                        Plugin.Log("Talent Pace: embedded ding.wav was not found (" + DingResource + ").");
                        s_dingFailed = true;
                        return null;
                    }

                    byte[] bytes = new byte[stream.Length];
                    int read = stream.Read(bytes, 0, bytes.Length);
                    if (read <= 0)
                    {
                        s_dingFailed = true;
                        return null;
                    }

                    s_ding = LoadWav(bytes, "talentpace_sr_levelup_ding");
                    if (s_ding == null)
                    {
                        s_dingFailed = true;
                        Plugin.Log("Talent Pace: could not load ding.wav as AudioClip.");
                    }
                }
            }
            catch (Exception ex)
            {
                s_dingFailed = true;
                Plugin.Log("Talent Pace: loading ding.wav failed: " + ex.Message);
            }

            return s_ding;
        }

        static GameObject ResolveSparklePrefab()
        {
            if (ZNetScene.instance == null)
            {
                return null;
            }

            for (int i = 0; i < SparklePrefabs.Length; i++)
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(SparklePrefabs[i]);
                if (prefab != null)
                {
                    return prefab;
                }
            }

            return null;
        }

        static void SpawnSparkle(Player player)
        {
            if (player == null)
            {
                return;
            }

            Transform head = player.m_head != null ? player.m_head : player.transform;
            EffectList skillFx = player.m_skillLevelupEffects;
            if (skillFx != null)
            {
                GameObject[] created = skillFx.Create(
                    head.position,
                    head.rotation,
                    head,
                    1f,
                    -1,
                    player.GetZDOID());
                if (created != null)
                {
                    for (int i = 0; i < created.Length; i++)
                    {
                        MuteSpawnedAudio(created[i]);
                    }
                }
            }

            GameObject prefab = ResolveSparklePrefab();
            if (prefab != null)
            {
                GameObject fx = UnityEngine.Object.Instantiate(prefab, player.GetCenterPoint(), Quaternion.identity);
                if (fx != null)
                {
                    MuteSpawnedAudio(fx);
                    UnityEngine.Object.Destroy(fx, SparkleLifetime);
                }
            }
        }

        /// <summary>Strip ZSFX / AudioSource from spawned VFX; particles stay visible.</summary>
        static void MuteSpawnedAudio(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            ZSFX[] zsfx = root.GetComponentsInChildren<ZSFX>(true);
            for (int i = 0; i < zsfx.Length; i++)
            {
                ZSFX z = zsfx[i];
                if (z == null)
                {
                    continue;
                }

                z.m_playOnAwake = false;
                z.m_minVol = 0f;
                z.m_maxVol = 0f;
                if (s_zsfxClips == null)
                {
                    s_zsfxClips = AccessTools.Field(typeof(ZSFX), "m_audioClips");
                }

                Type clipType = AccessTools.TypeByName("UnityEngine.AudioClip");
                if (s_zsfxClips != null && clipType != null)
                {
                    s_zsfxClips.SetValue(z, Array.CreateInstance(clipType, 0));
                }
            }

            Type audioSourceType = AccessTools.TypeByName("UnityEngine.AudioSource");
            if (audioSourceType == null)
            {
                return;
            }

            EnsureAudioSourceReflection(audioSourceType);
            Component[] sources = root.GetComponentsInChildren(audioSourceType, true);
            for (int i = 0; i < sources.Length; i++)
            {
                Component c = sources[i];
                if (c == null)
                {
                    continue;
                }

                try
                {
                    s_audioSourceStop?.Invoke(c, null);
                    s_audioVolume?.SetValue(c, 0f, null);
                    s_audioMute?.SetValue(c, true, null);
                }
                catch (Exception)
                {
                }
            }
        }

        static void EnsureAudioSourceReflection(Type audioSourceType)
        {
            if (audioSourceType == null)
            {
                return;
            }

            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
            if (s_audioSourceStop == null)
            {
                s_audioSourceStop = audioSourceType.GetMethod("Stop", inst, null, Type.EmptyTypes, null);
            }

            if (s_audioMute == null)
            {
                s_audioMute = audioSourceType.GetProperty("mute", inst);
            }

            if (s_audioVolume == null)
            {
                s_audioVolume = audioSourceType.GetProperty("volume", inst);
            }
        }

        // Minimal RIFF PCM loader (16-bit, mono or stereo).
        static UnityEngine.Object LoadWav(byte[] wav, string name)
        {
            if (wav == null || wav.Length < 44)
            {
                return null;
            }

            int channels = BitConverter.ToInt16(wav, 22);
            int sampleRate = BitConverter.ToInt32(wav, 24);
            int bitsPerSample = BitConverter.ToInt16(wav, 34);
            if (channels <= 0 || sampleRate <= 0 || bitsPerSample != 16)
            {
                return null;
            }

            int dataIndex = IndexOfDataChunk(wav);
            if (dataIndex < 0 || dataIndex + 8 >= wav.Length)
            {
                return null;
            }

            int dataSize = BitConverter.ToInt32(wav, dataIndex + 4);
            int sampleBytes = dataSize - (dataSize % 2);
            int sampleCount = sampleBytes / 2;
            if (sampleCount <= 0)
            {
                return null;
            }

            float[] samples = new float[sampleCount];
            int src = dataIndex + 8;
            for (int i = 0; i < sampleCount && src + 1 < wav.Length; i++)
            {
                short pcm = BitConverter.ToInt16(wav, src);
                samples[i] = pcm / 32768f;
                src += 2;
            }

            Type clipType = AccessTools.TypeByName("UnityEngine.AudioClip");
            if (clipType == null)
            {
                return null;
            }

            MethodInfo create = AccessTools.DeclaredMethod(
                clipType,
                "Create",
                new[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(bool) });
            MethodInfo setData = AccessTools.DeclaredMethod(clipType, "SetData", new[] { typeof(float[]), typeof(int) });
            if (create == null || setData == null)
            {
                return null;
            }

            UnityEngine.Object clip = create.Invoke(null, new object[] { name, sampleCount / channels, channels, sampleRate, false }) as UnityEngine.Object;
            if (clip == null)
            {
                return null;
            }

            setData.Invoke(clip, new object[] { samples, 0 });
            return clip;
        }

        static int IndexOfDataChunk(byte[] wav)
        {
            for (int i = 12; i + 8 < wav.Length;)
            {
                string id = System.Text.Encoding.ASCII.GetString(wav, i, 4);
                int size = BitConverter.ToInt32(wav, i + 4);
                if (id == "data")
                {
                    return i;
                }

                i += 8 + size;
                if (size % 2 != 0)
                {
                    i++;
                }
            }

            return -1;
        }
    }
}