using BepInEx;
using BepInEx.Logging;
using GlobalSettings;
using HarmonyLib;
using System;

namespace silksongfairsilk
{
    [BepInPlugin("com.yourname.silksong.fairsilk", "FairSilk", "0.2.0")]
    public class Plugin : BaseUnityPlugin
    {
        // Actual silk cache, in percentage of a silk strand                                             
        public static int silkCache = 0;
        public static int pendingSilk = 0;

        // Extra silk granted per elligible Needle Strike action, in percentage of a silk strand
        public static int seafarersilksteal = 60;
        public static int huntersilksteal = 200;
        public static int reapersilksteal = 400;
        public static int wanderersilksteal = 75;
        public static int witchsilksteal = 80;
        public static int beastsilksteal = 300;
        public static int architectsilksteal = 60;
        public static int shamansilksteal = 300;

        internal static ManualLogSource consoleLogger;

        private void Awake()
        {
            consoleLogger = base.Logger;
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
                    Plugin.silkCache += Plugin.seafarersilksteal;
                }
                else if (Gameplay.HunterCrest.IsEquipped || Gameplay.HunterCrest2.IsEquipped || Gameplay.HunterCrest3.IsEquipped)
                {
                    Plugin.silkCache += Plugin.huntersilksteal;
                }
                else if (Gameplay.ReaperCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.reapersilksteal;
                }
                else if (Gameplay.WandererCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.wanderersilksteal;
                }
                else if (Gameplay.WitchCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.witchsilksteal;
                }
                else if (Gameplay.WarriorCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.beastsilksteal;
                }
                else if (Gameplay.ToolmasterCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.architectsilksteal;
                }
                else if (Gameplay.SpellCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.shamansilksteal;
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