using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using GlobalSettings;
using HarmonyLib;
using System;

namespace silksongfairsilk
{
    [BepInPlugin("com.wickedhatman.silksong.fairsilk", "FairSilk", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        // Actual silk cache, in percentage of a silk strand                                             
        public static int silkCache = 0;
        public static int pendingSilk = 0;

        // Sliders for the extra silk granted per elligible Needle Strike action, in percentage of a silk strand
        public static ConfigEntry<int> seafarersilksteal;
        public static ConfigEntry<int> huntersilksteal;
        public static ConfigEntry<int> reapersilksteal;
        public static ConfigEntry<int> wanderersilksteal;
        public static ConfigEntry<int> witchsilksteal;
        public static ConfigEntry<int> beastsilksteal;
        public static ConfigEntry<int> architectsilksteal;
        public static ConfigEntry<int> shamansilksteal;

        internal static ManualLogSource consoleLogger;

        private void Awake()
        {
            consoleLogger = base.Logger;

            // Slider configuration
            seafarersilksteal = Config.Bind("Needle Strike Silk Regen", "Seafarer", 60, new ConfigDescription("value of silk gained, in percentage of a silk strand, with each hit of the Seafarer Crest Needle Strike (5 hits in total)", new AcceptableValueRange<int>(20, 180)));
            huntersilksteal = Config.Bind("Needle Strike Silk Regen", "Hunter", 200, new ConfigDescription("value of silk gained, in percentage of a silk strand, with each hit of the Hunter Crest Needle Strike (2 hits in total)", new AcceptableValueRange<int>(50, 450)));
            reapersilksteal = Config.Bind("Needle Strike Silk Regen", "Reaper", 400, new ConfigDescription("value of silk gained, in percentage of a silk strand, with the Reaper Crest Needle Strike", new AcceptableValueRange<int>(100, 900)));
            wanderersilksteal = Config.Bind("Needle Strike Silk Regen", "Wanderer", 60, new ConfigDescription("value of silk gained, in percentage of a silk strand, with each hit of the Wanderer Crest Needle Strike (5 hits in total)", new AcceptableValueRange<int>(20, 180)));
            witchsilksteal = Config.Bind("Needle Strike Silk Regen", "Witch", 80, new ConfigDescription("value of silk gained, in percentage of a silk strand, with each hit of the Witch Crest Needle Strike (max 6 hits)", new AcceptableValueRange<int>(30, 240)));
            beastsilksteal = Config.Bind("Needle Strike Silk Regen", "Beast", 300, new ConfigDescription("value of silk gained, in percentage of a silk strand, the Beast Crest Needle Strike", new AcceptableValueRange<int>(100, 900)));
            architectsilksteal = Config.Bind("Needle Strike Silk Regen", "Architect", 60, new ConfigDescription("value of silk gained, in percentage of a silk strand, with each hit of the Architect Crest Needle Strike (5 hits in total)", new AcceptableValueRange<int>(20, 180)));
            shamansilksteal = Config.Bind("Needle Strike Silk Regen", "Shaman", 300, new ConfigDescription("value of silk gained, in percentage of a silk strand, with the Shaman Crest Needle Strike", new AcceptableValueRange<int>(100, 900)));

            Harmony.CreateAndPatchAll(typeof(SilkDebtHandler));
            Harmony.CreateAndPatchAll(typeof(NeedleSilk));
        }
    }

    // Sink debt treatment patch class, adds the pending silk every new frame, if applicable
    public static class SilkDebtHandler
    {
        [HarmonyPatch(typeof(HeroController), "FixedUpdate")]
        [HarmonyPrefix]
        private static void PaySilkPrefix(HeroController __instance)
        {
            if (Plugin.pendingSilk > 0)
            {
                __instance.AddSilk(1, true);
                Plugin.pendingSilk -= 1;
            }
        }
    }

    // Needle Strike Silk Gain Patch Class
    public static class NeedleSilk
    {
        // Target class: HeroController SilkGain method with HitInstance parameter
        [HarmonyPatch(typeof(HeroController), nameof(HeroController.SilkGain), new Type[] { typeof(HitInstance) })]

        // Postfix runs immediately after the original AddSilk method
        [HarmonyPostfix]
        public static void NeedleSilkPrefix(HeroController __instance, HitInstance hitInstance)
        {
            // Evaluates the attack type, also forces attack type to 7 (Needle Strike) if it's the first hit of a multi-hit Needle Strike
            int attackTypeValue = (int)hitInstance.AttackType;
            switch (hitInstance.SilkGeneration)
            {
                case HitSilkGeneration.FirstHit:
                    attackTypeValue = 7;
                    break;
            }

            Plugin.consoleLogger.LogInfo($"Attack Type: {attackTypeValue}");

            // Checks if it's a Needle Strike
            if (attackTypeValue == 7 || attackTypeValue == 16)
            {
                // Checks if it's the first hit
                if (hitInstance.IsFirstHit)
                {
                    //Sets the silk cache to 0 (resets count) and removes 1 silk strand
                    Plugin.silkCache = 0;
                    __instance.TakeSilk(1);
                }

                // Adds the corresponding silk amounts of every Needle Strike Crest to the silk cache
                if (Gameplay.SeafarerV1Crest.IsEquipped || Gameplay.SeafarerV2Crest.IsEquipped)
                {
                    Plugin.silkCache += ((int)Plugin.seafarersilksteal.Value);
                }
                else if (Gameplay.HunterCrest.IsEquipped || Gameplay.HunterCrest2.IsEquipped || Gameplay.HunterCrest3.IsEquipped)
                {
                    Plugin.silkCache += ((int)Plugin.huntersilksteal.Value);
                }
                else if (Gameplay.ReaperCrest.IsEquipped)
                {
                    Plugin.silkCache += ((int)Plugin.reapersilksteal.Value);
                }
                else if (Gameplay.WandererCrest.IsEquipped)
                {
                    Plugin.silkCache += ((int)Plugin.wanderersilksteal.Value);
                }
                else if (Gameplay.WitchCrest.IsEquipped)
                {
                    Plugin.silkCache += ((int)Plugin.witchsilksteal.Value);
                }
                else if (Gameplay.WarriorCrest.IsEquipped)
                {
                    Plugin.silkCache += ((int)Plugin.beastsilksteal.Value);
                }
                else if (Gameplay.ToolmasterCrest.IsEquipped)
                {
                    Plugin.silkCache += ((int)Plugin.architectsilksteal.Value);
                }
                else if (Gameplay.SpellCrest.IsEquipped)
                {
                    Plugin.silkCache += ((int)Plugin.shamansilksteal.Value);
                }

                Plugin.consoleLogger.LogInfo($"Silk Cache: {(Plugin.silkCache)}");

                // Adds the corresponding silk when spilling over 100% of the silk cache (a silk strand worthy) to the silk debt tab and removes the same amount from the cache
                if (Plugin.silkCache >= 100)
                {
                    int silkMutliplier = (int)Math.Floor((((double)Plugin.silkCache)) / 100);
                    Plugin.pendingSilk += silkMutliplier;
                    Plugin.silkCache -= (silkMutliplier * 100);
                }
            }
        }
    }
}