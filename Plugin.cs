using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Suikoden_Fix.Patches;
using Suikoden_Fix.Tools.Patch;
using System;
using System.Reflection;

namespace Suikoden_Fix;

[BepInPlugin("d3xMachina.suikoden_fix", "Suikoden Fix", "1.5.3")]
public partial class Plugin : BasePlugin
{
    public static new ManualLogSource Log { get; private set; }
    public static new ModConfiguration Config { get; private set; }

    public override void Load()
    {
        Log = base.Log;

        Log.LogInfo("Loading...");

        CheckGameVersion();

        Config = new ModConfiguration(base.Config);
        Config.Init();

        if (ModComponent.Inject())
        {
            if (!Config.DisableBinaryPatches.Value)
            {
                // Just in case but it seems it's not needed
                Log.LogInfo("Il2Cpp Initialization...");

                MemoryPatcher.WaitIl2CppInit();
                MemoryPatcher.AttachIl2Cpp();
            }

            ApplyPatches();

            // Don't detach Il2Cpp thread otherwise it crashes
        }
    }

    private static void ApplyPatches()
    {
        bool fastTransition = false;
        bool disableBattleSpeedChange = false;
        bool disableSoundEffect = false;
        bool menuDetection = false;
        bool gameTimer = false;
        bool inputConflict = false;

        if (Config.FPS.Value >= 0 || Config.Vsync.Value >= 0 || Config.NoFrameSkip.Value)
        {
            ApplyPatch(typeof(FrameratePatch));
        }

        if (Config.SkipSplashscreens.Value || Config.SkipMovies.Value)
        {
            ApplyPatch(typeof(SkipIntroPatch));
        }

        if (Config.DisableVignette.Value || Config.DisableMaskedVignette.Value)
        {
            ApplyPatch(typeof(DisableVignettePatch));
        }

        if (Config.DisableDepthOfField.Value ||
            (Config.BloomMultiplier.Value != 1f && Config.BloomMultiplier.Value >= 0))
        {
            ApplyPatch(typeof(PostProcessPatch));
        }

        if (Config.ToggleDash.Value || Config.DisableDiagonalMovements.Value)
        {
            ApplyPatch(typeof(InputMovementsPatch));

            if (Config.ToggleDash.Value)
            {
                menuDetection = true;
            }
        }

        if (Config.ZoneTransitionFactor.Value >= 0f)
        {
            ApplyPatch(typeof(FastZoneTransitionGSD1Patch));
            fastTransition = true;
        }

        if (Config.ZoneTransitionFactor2.Value >= 0f)
        {
            ApplyPatch(typeof(FastZoneTransitionGSD2Patch));
            fastTransition = true;
        }

        if (Config.LoadingTransitionFactor.Value >= 0f)
        {
            ApplyPatch(typeof(FastLoadingTransitionPatch));
            fastTransition = true;
        }

        if (Config.TitleMenuTransitionFactor.Value >= 0f)
        {
            ApplyPatch(typeof(FastTitleMenuTransitionPatch));
            fastTransition = true;
        }

        if (fastTransition)
        {
            ApplyPatch(typeof(FastTransitionPatch));
        }

        if (Config.SpedUpMusic.Value >= 0 || Config.SpedUpSoundEffect.Value >= 0)
        {
            ApplyPatch(typeof(SpedUpSoundPatch));
        }

        if (Config.SpeedHackFactor.Value > 1)
        {
            ApplyPatch(typeof(SpeedHackPatch));
            disableBattleSpeedChange = true;
            menuDetection = true;
            gameTimer = true;
        }

        if (Config.RememberBattleSpeed.Value)
        {
            disableBattleSpeedChange = true;
            menuDetection = true;
        }

        if (disableBattleSpeedChange)
        {
            ApplyPatch(typeof(DisableBattleSpeedChangePatch));
        }

        if (menuDetection)
        {
            ApplyPatch(typeof(MenuDetectionPatch));
        }

        if (Config.DisableMessageWindowSound.Value)
        {
            ApplyPatch(typeof(DisableMessageWindowSoundPatch));
            disableSoundEffect = true;
        }

        if (Config.DisableStartledSound.Value)
        {
            ApplyPatch(typeof(DisableReactionSoundPatch));
            disableSoundEffect = true;
        }

        if (disableSoundEffect)
        {
            ApplyPatch(typeof(DisableSoundEffectPatch));
        }

        if (!Config.WindowBGColor.Value.IsNullOrWhiteSpace())
        {
            ApplyPatch(typeof(WindowColorPatch));
        }

        if (Config.ClassicMode.Value)
        {
            ApplyPatch(typeof(ClassicModePatch));
        }

        if (Config.ExitApplication.Value)
        {
            ApplyPatch(typeof(ExitApplicationPatch));
        }

        if (Config.ResetGame.Value)
        {
            ApplyPatch(typeof(ResetGamePatch));
        }

        if (Config.PauseGame.Value)
        {
            ApplyPatch(typeof(PauseGamePatch));
            gameTimer = true;
            inputConflict = true;
        }

        if (gameTimer)
        {
            ApplyPatch(typeof(GameTimerPatch));
        }

        if (Config.EditSave.Value)
        {
            ApplyPatch(typeof(EditSavePatch));
        }

        if (Config.PlayerDamageMultiplier.Value != 1f || Config.MonsterDamageMultiplier.Value != 1f)
        {
            ApplyPatch(typeof(DamageMultiplierPatch));
        }

        if (Config.MonsterHealthMultiplier.Value != 1f)
        {
            ApplyPatch(typeof(HealthMultiplierPatch));
        }

        if (Config.MonsterStatMultiplier.Value != (string)Config.MonsterStatMultiplier.DefaultValue)
        {
            ApplyPatch(typeof(StatsMultiplierGSD1Patch));
        }

        if (Config.MonsterStatMultiplier2.Value != (string)Config.MonsterStatMultiplier2.DefaultValue)
        {
            ApplyPatch(typeof(StatsMultiplierGSD2Patch));
        }

        if (Config.ExperienceMultiplier.Value != 1f)
        {
            ApplyPatch(typeof(ExperienceMultiplierPatch));
        }

        if (Config.MoneyMultiplier.Value != 1f)
        {
            ApplyPatch(typeof(MoneyMultiplierPatch));
        }

        if (Config.LootMultiplier.Value != 1f)
        {
            ApplyPatch(typeof(LootMultiplierPatch));
        }

        if (Config.InstantMessage.Value)
        {
            ApplyPatch(typeof(InstantMessagePatch));
        }

        if (Config.EncounterRateMultiplier.Value != 1f)
        {
            ApplyPatch(typeof(EncounterRatePatch));
        }

        if ((Config.Height.Value > 0 && Config.Width.Value > 0) || Config.Fullscreen.Value >= 0)
        {
            ApplyPatch(typeof(ResolutionPatch));
        }

        if (Config.RecoverHpAfterBattle.Value || Config.RecoverMpAfterBattle.Value)
        {
            ApplyPatch(typeof(RecoverAfterBattlePatch));
        }

        if (Config.DisableAutoSaveNotification.Value)
        {
            ApplyPatch(typeof(DisableAutoSaveNotificationPatch));
        }

        if (Config.UncapMoney.Value)
        {
            ApplyPatch(typeof(UncapMoneyPatch));
        }

        if (Config.InstantRichmondInvestigation.Value)
        {
            ApplyPatch(typeof(InstantRichmondInvestigationPatch));
        }

        if (Config.BackupSave.Value > 0)
        {
            ApplyPatch(typeof(BackupSavesPatch));
        }

        if (Config.InstantShop.Value)
        {
            ApplyPatch(typeof(InstantShopPatch));
        }

        if (Config.StallionBoons.Value)
        {
            ApplyPatch(typeof(StallionBoonsPatch));
        }

        if (Config.SaveAnywhere.Value >= 0)
        {
            ApplyPatch(typeof(SaveAnywherePatch));
            inputConflict = true;
        }

        if (Config.RareFindsAlwaysInStock.Value)
        {
            ApplyPatch(typeof(RareFindsAlwaysInStockPatch));
        }

        if (Config.EasyMinigames.Value)
        {
            ApplyPatch(typeof(EasyMinigamesPatch));
        }

        if (Config.BetterLeona.Value)
        {
            ApplyPatch(typeof(BetterLeonaPatch));
        }

        if (Config.BetterSanchez.Value)
        {
            ApplyPatch(typeof(BetterSanchezPatch));
        }

        if (Config.SmoothSprites.Value)
        {
            ApplyPatch(typeof(SmoothSpritesPatch));
        }

        if (Config.EditText.Value > 0)
        {
            LogTextPatch.RemoveLogs();

            ApplyPatch(typeof(EditTextPatch));

            if (Config.EditText.Value > 1)
            {
                ApplyPatch(typeof(LogTextPatch));
            }
        }

        if (inputConflict)
        {
            ApplyPatch(typeof(InputConflictPatch));
        }

        if (Config.MoreTeleportLocations.Value)
        {
            ApplyPatch(typeof(MoreTeleportLocationsPatch));
        }

        if (Config.AllItemsInHQ.Value > 0)
        {
            ApplyPatch(typeof(AllItemsInHQPatch));
        }

        if (!Config.CustomFontUI.Value.IsNullOrWhiteSpace() || !Config.CustomFontMessage.Value.IsNullOrWhiteSpace())
        {
            ApplyPatch(typeof(CustomFontPatch));
        }

        if (Config.SaveSlots.Value > 0)
        {
            ApplyPatch(typeof(SaveSlotsPatch));
        }

        Log.LogInfo("Patches applied!");
    }

    private static void ApplyPatch(Type type)
    {
        Log.LogInfo($"Patching {type.Name}...");

        Harmony.CreateAndPatchAll(type);

        if (!Config.DisableBinaryPatches.Value)
        {
            // Execute the PatchAssembly method if there is one
            MethodInfo patchMethod = type.GetMethod("PatchAssembly", BindingFlags.NonPublic | BindingFlags.Static);
            patchMethod?.Invoke(null, null);
        }

        MethodInfo initializeMethod = type.GetMethod("Initialize", BindingFlags.NonPublic | BindingFlags.Static);
        initializeMethod?.Invoke(null, null);
    }

    private static void CheckGameVersion()
    {
        var gameVersion = UnityEngine.Application.version.Trim();
        if (gameVersion == "1.0.4" || gameVersion == "1.0.3")
        {
            Log.LogInfo($"Game version: {gameVersion}");
            return;
        }

        if (gameVersion == "")
        {
            gameVersion = "unknown";
        }

        Log.LogWarning(
            $"The plugin was not tested with this version of the game ({gameVersion}) and might not work correctly!" +
             " The plugin is compatible with the versions 1.0.4 and 1.0.3."
        );
    }
}
