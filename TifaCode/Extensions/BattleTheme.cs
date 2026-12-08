using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace Tifa.TifaCode.Extensions;

public static class BattleTheme
{
    private const string MusicBus = "bus:/master/music";

    private const float MusicVolume = -10f;
    private const float FanfareVolume = -11f;
    private const float GameOverVolume = -11f;

    private static bool _vanillaMusicMuted;
    private static float _savedMusicBusVolume = 1f;

    private static AudioStreamPlayer? _battlePlayer;
    private static AudioStreamPlayer? _fanfarePlayer;
    private static AudioStreamPlayer? _gameOverPlayer;

    public static bool IsBattleThemeActive =>
        (_battlePlayer != null && GodotObject.IsInstanceValid(_battlePlayer)) ||
        (_fanfarePlayer != null && GodotObject.IsInstanceValid(_fanfarePlayer)) ||
        (_gameOverPlayer != null && GodotObject.IsInstanceValid(_gameOverPlayer));

    private const string VictoryFanfare =
        "res://Tifa/music/4-19 - Victory Fanfare.mp3";

    private const string VictoryFanfareShort =
        "res://Tifa/music/4-19 - Victory Fanfare.mp3";

    private const string GameOverTheme =
        "res://Tifa/music/3-11 - Game Over.mp3";

    // ============================================================
    // NORMAL
    // ============================================================

    private static readonly string[] Act1Normal =
    [
        "res://Tifa/music/1-03 - Bombing Mission.mp3",
        "res://Tifa/music/2-04 - Let the Battles Begin! - A Mercs Job.mp3"
    ];

    private static readonly string[] Act2Normal =
    [
        "res://Tifa/music/1-03 - Bombing Mission.mp3",
        "res://Tifa/music/2-04 - Let the Battles Begin! - A Mercs Job.mp3",
        "res://Tifa/music/3-02 - Hurry!.mp3"
    ];

    private static readonly string[] Act3Normal =
    [
        "res://Tifa/music/1-03 - Bombing Mission.mp3",
        "res://Tifa/music/2-04 - Let the Battles Begin! - A Mercs Job.mp3",
        "res://Tifa/music/3-02 - Hurry!.mp3",
    ];

    // ============================================================
    // ELITE
    // ============================================================

    private static readonly string[] Act1Elite =
    [
        "res://Tifa/music/3-02 - Hurry!.mp3",
        "res://Tifa/music/1-07 - Scorpion Sentinel.mp3",
    ];

    private static readonly string[] Act2Elite =
    [
        "res://Tifa/music/1-07 - Scorpion Sentinel.mp3",
        "res://Tifa/music/3-14 - The Airbuster.mp3"
    ];

    private static readonly string[] Act3Elite =
    [
        "res://Tifa/music/1-07 - Scorpion Sentinel.mp3",
        "res://Tifa/music/3-14 - The Airbuster.mp3"
    ];

    // ============================================================
    // BOSS
    // ============================================================

    private static readonly string[] Act1Boss =
    [
        "res://Tifa/music/3-14 - The Airbuster.mp3"
    ];

    private static readonly string[] Act2Boss =
    [
        "res://Tifa/music/Jenova_part1.mp3",
    ];

    private static readonly string[] Act3Boss =
    [
        "res://Tifa/music/jenova_part2.mp3"
    ];

    // ============================================================
    // VANILLA MUSIC CONTROL
    // ============================================================

    public static void StopVanillaMusicOnly()
    {
        var controller = NRunMusicController.Instance;

        if (controller == null)
            return;

        var proxy = AccessTools.Field(
            typeof(NRunMusicController),
            "_proxy"
        ).GetValue(controller) as Node;

        proxy?.Call("stop_music");
    }

    public static void ResumeVanillaMusic()
    {
        var controller = NRunMusicController.Instance;

        if (controller == null)
            return;

        var proxy = AccessTools.Field(
            typeof(NRunMusicController),
            "_proxy"
        ).GetValue(controller) as Node;

        string? currentTrack =
            AccessTools.Field(
                typeof(NRunMusicController),
                "_currentTrack"
            ).GetValue(controller) as string;

        proxy?.Call("stop_music");

        if (!string.IsNullOrEmpty(currentTrack))
        {
            proxy?.Call(
                "update_music",
                currentTrack
            );

            proxy?.Call(
                "update_global_parameter",
                "Progress",
                7
            );
        }
    }

    public static void RestoreVanillaMusic()
    {
        if (!_vanillaMusicMuted)
            return;

        if (FmodAudio.BusExists(MusicBus))
        {
            float currentBgmVolume =
                SaveManager.Instance?
                    .SettingsSave?
                    .VolumeBgm
                ?? _savedMusicBusVolume;

            FmodAudio.SetBusVolume(
                MusicBus,
                currentBgmVolume
            );

            GD.Print(
                $"Restored STS2 music bus to {currentBgmVolume}"
            );
        }

        _vanillaMusicMuted = false;
    }

    // ============================================================
    // VOLUME
    // ============================================================

    private static float ScaleDbByBgmSetting(
        float baseVolumeDb)
    {
        float bgmSetting =
            SaveManager.Instance?
                .SettingsSave?
                .VolumeBgm
            ?? 1f;

        if (bgmSetting <= 0f)
            return -80f;

        float linearVolume =
            Mathf.DbToLinear(baseVolumeDb);

        linearVolume *= bgmSetting;

        return Mathf.LinearToDb(
            Math.Max(linearVolume, 0.0001f)
        );
    }

    public static void RefreshCustomMusicVolumes()
    {
        SetPlayerVolume(
            _battlePlayer,
            MusicVolume
        );

        SetPlayerVolume(
            _fanfarePlayer,
            FanfareVolume
        );

        SetPlayerVolume(
            _gameOverPlayer,
            GameOverVolume
        );
    }

    private static void SetPlayerVolume(
        AudioStreamPlayer? player,
        float baseVolumeDb)
    {
        if (player == null)
            return;

        if (!GodotObject.IsInstanceValid(player))
            return;

        player.VolumeDb =
            ScaleDbByBgmSetting(baseVolumeDb);
    }

    // ============================================================
    // BATTLE MUSIC
    // ============================================================

    public static void Play(
        ulong netId,
        int actIndex,
        RoomType roomType)
    {
        if (!TifaConfig.EnableCustomBattleMusic)
            return;

        if (!IsLocalPlayer(netId))
            return;

        StopBattleMusic();
        StopFanfare();
        StopGameOverMusic();

        StopVanillaMusicOnly();

        string[] pool =
            GetPool(actIndex, roomType);

        if (pool.Length == 0)
            return;

        string path =
            pool[Random.Shared.Next(pool.Length)];

        AudioStream? stream =
            GD.Load<AudioStream>(path);

        if (stream == null)
        {
            GD.PrintErr(
                $"Failed to load Tifa battle music: {path}"
            );

            return;
        }

        // Loop battle tracks.
        if (stream is AudioStreamMP3 mp3)
        {
            mp3.Loop = true;
        }

        var player = new AudioStreamPlayer
        {
            Name = "TifaBattleMusic",
            Stream = stream,
            Bus = "Master",
            VolumeDb = ScaleDbByBgmSetting(
                MusicVolume
            )
        };

        _battlePlayer = player;

        player.Finished += () =>
        {
            if (ReferenceEquals(
                _battlePlayer,
                player))
            {
                _battlePlayer = null;
            }

            if (GodotObject.IsInstanceValid(player))
            {
                player.QueueFree();
            }
        };

        Node? parent = NRun.Instance;

        if (parent == null)
            parent = NGame.Instance;

        if (parent == null)
        {
            _battlePlayer = null;
            player.QueueFree();
            return;
        }

        parent.AddChild(player);
        player.Play();

        GD.Print(
            $"Playing looping Tifa music: {path}"
        );
    }

    private static void StopBattleMusic()
    {
        StopPlayer(ref _battlePlayer);
    }

    // ============================================================
    // VICTORY FANFARE
    // ============================================================

    public static void PlayVictoryFanfare(
        ulong netId,
        bool isBoss)
    {
        if (!TifaConfig.EnableCustomVictoryMusic)
            return;

        if (!IsLocalPlayer(netId))
            return;

        StopBattleMusic();
        StopFanfare();
        StopGameOverMusic();

        StopVanillaMusicOnly();

        string path = isBoss
            ? VictoryFanfare
            : VictoryFanfareShort;

        AudioStream? stream =
            GD.Load<AudioStream>(path);

        if (stream == null)
        {
            GD.PrintErr(
                $"Failed to load Tifa victory music: {path}"
            );

            return;
        }

        var player = new AudioStreamPlayer
        {
            Name = "TifaVictoryFanfare",
            Stream = stream,
            Bus = "Master",
            VolumeDb = ScaleDbByBgmSetting(
                FanfareVolume
            )
        };

        _fanfarePlayer = player;

        player.Finished += () =>
        {
            if (ReferenceEquals(
                _fanfarePlayer,
                player))
            {
                _fanfarePlayer = null;
            }

            if (GodotObject.IsInstanceValid(player))
            {
                player.QueueFree();
            }
        };

        Node? parent = NRun.Instance;

        if (parent == null)
            parent = NGame.Instance;

        if (parent == null)
        {
            _fanfarePlayer = null;
            player.QueueFree();
            return;
        }

        parent.AddChild(player);
        player.Play();

        GD.Print(
            $"Playing Tifa victory fanfare: {path}"
        );
    }

    private static void StopFanfare()
    {
        StopPlayer(ref _fanfarePlayer);
    }

    // ============================================================
    // GAME OVER
    // ============================================================

    public static void PlayGameOverTheme()
    {
        if (!TifaConfig.EnableCustomGameOverMusic)
            return;

        StopBattleMusic();
        StopFanfare();
        StopGameOverMusic();

        StopVanillaMusicOnly();

        AudioStream? stream =
            GD.Load<AudioStream>(GameOverTheme);

        if (stream == null)
        {
            GD.PrintErr(
                $"Failed to load Tifa game over music: {GameOverTheme}"
            );

            return;
        }

        var player = new AudioStreamPlayer
        {
            Name = "TifaGameOverMusic",
            Stream = stream,
            Bus = "Master",
            VolumeDb = ScaleDbByBgmSetting(
                GameOverVolume
            )
        };

        _gameOverPlayer = player;

        player.Finished += () =>
        {
            if (ReferenceEquals(
                _gameOverPlayer,
                player))
            {
                _gameOverPlayer = null;
            }

            if (GodotObject.IsInstanceValid(player))
            {
                player.QueueFree();
            }
        };

        Node? parent = NRun.Instance;

        if (parent == null)
            parent = NGame.Instance;

        if (parent == null)
        {
            _gameOverPlayer = null;
            player.QueueFree();
            return;
        }

        parent.AddChild(player);
        player.Play();

        GD.Print(
            "Playing Tifa game over theme"
        );
    }

    private static void StopGameOverMusic()
    {
        StopPlayer(ref _gameOverPlayer);
    }

    // ============================================================
    // CLEANUP
    // ============================================================

    public static void Stop()
    {
        StopBattleMusic();
        StopFanfare();
        StopGameOverMusic();

        ResumeVanillaMusic();

        GD.Print(
            "Stopped all Tifa music"
        );
    }

    private static void StopPlayer(
        ref AudioStreamPlayer? playerField)
    {
        AudioStreamPlayer? player =
            playerField;

        // Clear the field before freeing the node.
        playerField = null;

        if (player == null)
            return;

        if (!GodotObject.IsInstanceValid(player))
            return;

        player.Stop();
        player.QueueFree();
    }

    // ============================================================
    // POOL SELECTION
    // ============================================================

    private static string[] GetPool(
        int actIndex,
        RoomType roomType)
    {
        if (roomType == RoomType.Boss)
        {
            return actIndex switch
            {
                1 => Act1Boss,
                2 => Act2Boss,
                _ => Act3Boss
            };
        }

        if (roomType == RoomType.Elite)
        {
            return actIndex switch
            {
                1 => Act1Elite,
                2 => Act2Elite,
                _ => Act3Elite
            };
        }

        return actIndex switch
        {
            1 => Act1Normal,
            2 => Act2Normal,
            _ => Act3Normal
        };
    }

    private static bool IsLocalPlayer(
        ulong netId)
    {
        return RunManager.Instance != null
            && RunManager.Instance.NetService != null
            && netId ==
                RunManager.Instance.NetService.NetId;
    }
}

// ================================================================
// PROCEED CLEANUP
// ================================================================

[HarmonyPatch(
    typeof(NProceedButton),
    "OnRelease")]
public static class StopTifaMusicOnProceedPatch
{
    [HarmonyPostfix]
    public static void Postfix()
    {
        BattleTheme.Stop();
    }
}

// ================================================================
// MAIN MENU RESTORE
// ================================================================

[HarmonyPatch(
    typeof(NMainMenu),
    "_Ready")]
public static class RestoreTifaMusicOnMainMenuPatch
{
    [HarmonyPostfix]
    public static void Postfix()
    {
        BattleTheme.Stop();
    }
}

// ================================================================
// BGM SLIDER SYNC
// ================================================================

[HarmonyPatch(
    typeof(NAudioManager),
    nameof(NAudioManager.SetBgmVol))]
public static class TifaBgmVolumeSyncPatch
{
    [HarmonyPostfix]
    public static void Postfix(float __0)
    {
        BattleTheme.RefreshCustomMusicVolumes();
    }
}