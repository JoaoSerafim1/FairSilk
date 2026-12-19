using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using GlobalSettings;
using HarmonyLib;
using System;

namespace silksongfairsilk
{
    [BepInPlugin("com.wickedhatman.silksong.fairsilk", "FairSilk", "1.2.2")]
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
        public static ConfigEntry<int> reaperbindbonus;
        public static ConfigEntry<int> beastbindbonus;
        public static ConfigEntry<int> hunterfocusbonus;
        public static ConfigEntry<int> wandererfocusbonus;

        internal static ManualLogSource consoleLogger;

        private void Awake()
        {
            consoleLogger = base.Logger;

            // Slider configuration
            seafarersilksteal = Config.Bind("Needle Strike Base", "Seafarer Crest Silk", 40, new ConfigDescription("Value of silk gained, in percentage of a silk strand, with each hit of the Seafarer Crest Needle Strike (5 hits in total.)", new AcceptableValueRange<int>(0, 160)));
            huntersilksteal = Config.Bind("Needle Strike Base", "Hunter Crest Silk", 50, new ConfigDescription("Value of silk gained, in percentage of a silk strand, with each hit of the Hunter Crest Needle Strike (2 hits in total.)", new AcceptableValueRange<int>(0, 400)));
            reapersilksteal = Config.Bind("Needle Strike Base", "Reaper Crest Silk", 300, new ConfigDescription("Value of silk gained, in percentage of a silk strand, with the Reaper Crest Needle Strike", new AcceptableValueRange<int>(0, 800)));
            wanderersilksteal = Config.Bind("Needle Strike Base", "Wanderer Crest Silk", 50, new ConfigDescription("Value of silk gained, in percentage of a silk strand, with each hit of the Wanderer Crest Needle Strike (4 hits in total.)", new AcceptableValueRange<int>(0, 200)));
            witchsilksteal = Config.Bind("Needle Strike Base", "Witch Crest Silk", 75, new ConfigDescription("Value of silk gained, in percentage of a silk strand, with each hit of the Witch Crest Needle Strike (max 6 hits, average 4.)", new AcceptableValueRange<int>(0, 200)));
            beastsilksteal = Config.Bind("Needle Strike Base", "Beast Crest Silk", 200, new ConfigDescription("Value of silk gained, in percentage of a silk strand, the Beast Crest Needle Strike.", new AcceptableValueRange<int>(0, 800)));
            architectsilksteal = Config.Bind("Needle Strike Base", "Architect Crest Silk", 40, new ConfigDescription("Value of silk gained, in percentage of a silk strand, with each hit of the Architect Crest Needle Strike (5 hits in total.)", new AcceptableValueRange<int>(0, 160)));
            shamansilksteal = Config.Bind("Needle Strike Base", "Shaman Crest Silk", 200, new ConfigDescription("Value of silk gained, in percentage of a silk strand, with the Shaman Crest Needle Strike.", new AcceptableValueRange<int>(0, 800)));
            hunterfocusbonus = Config.Bind("Bind/Focus State Bonus", "Hunter Crest Silk", 50, new ConfigDescription("Value of bonus silk gained, in percentage of a silk strand, when hitting an enemy with the Hunter Crest Needle Strike while focused.", new AcceptableValueRange<int>(0, 300)));
            reaperbindbonus = Config.Bind("Bind/Focus State Bonus", "Reaper Crest Silk", 200, new ConfigDescription("Value of bonus silk gained, in percentage of a silk strand, when hitting an enemy with the Reaper Crest Needle Strike after binding.", new AcceptableValueRange<int>(0, 600)));
            wandererfocusbonus = Config.Bind("Bind/Focus State Bonus", "Wanderer Crest Silk", 25, new ConfigDescription("Value of bonus silk gained, in percentage of a silk strand, when hitting an enemy with the Wanderer Crest Needle Strike while focused.", new AcceptableValueRange<int>(0, 150)));
            beastbindbonus = Config.Bind("Bind/Focus State Bonus", "Beast Crest Silk", 100, new ConfigDescription("Value of bonus silk gained, in percentage of a silk strand, when hitting an enemy with the Beast Crest Needle Strike after binding.", new AcceptableValueRange<int>(0, 600)));

            Harmony.CreateAndPatchAll(typeof(NeedleSilk));
        }
    }

    // Silk Gain Patch Class
    public static class NeedleSilk
    {
        // Target class: HeroController SilkGain method with HitInstance parameter
        [HarmonyPatch(typeof(HeroController), nameof(HeroController.SilkGain), new Type[] { typeof(HitInstance) })]

        // Postfix runs immediately after the original AddSilk method
        [HarmonyPostfix]
        public static void NeedleSilkPrefix(HeroController __instance, HitInstance hitInstance)
        {
            // Evaluates the attack type
            int attackTypeValue = (int)hitInstance.AttackType;

            Plugin.consoleLogger.LogDebug($"Attack Type: {attackTypeValue}");

            // Forces attack type to 7 (Single-hitting Needle Strike) if it's the first hit of a multi-hit Needle Strike
            if (attackTypeValue == 0)
            {
                switch (hitInstance.SilkGeneration)
                {
                    // Most hits
                    case HitSilkGeneration.FirstHit:
                        attackTypeValue = 7;
                        break;
                    // Witch Crest non-first hits
                    case HitSilkGeneration.None:
                        attackTypeValue = 7;
                        break;
                    case HitSilkGeneration.Full:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            // Checks if it's a Needle Strike
            if (attackTypeValue == 7 || attackTypeValue == 16)
            {

                // Adds the corresponding silk amounts of every Needle Strike Crest to the silk cache
                if (Gameplay.SeafarerV1Crest.IsEquipped || Gameplay.SeafarerV2Crest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.seafarersilksteal.Value;
                }
                else if (Gameplay.HunterCrest.IsEquipped || Gameplay.HunterCrest2.IsEquipped || Gameplay.HunterCrest3.IsEquipped)
                {
                    Plugin.silkCache += Plugin.huntersilksteal.Value;

                    // Adds hunter  focus bonuses, if applicable
                    if (__instance.HunterUpgState.CurrentMeterHits >= 6)
                    {
                        Plugin.silkCache += Plugin.hunterfocusbonus.Value;

                        if (__instance.HunterUpgState.CurrentMeterHits >= 12)
                        {
                            Plugin.silkCache += Plugin.hunterfocusbonus.Value;
                        }
                    }
                }
                else if (Gameplay.ReaperCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.reapersilksteal.Value;

                    // Adds reaper bind bonus, if applicable
                    if (__instance.ReaperState.IsInReaperMode)
                    {
                        Plugin.silkCache += Plugin.reaperbindbonus.Value;
                    }
                }
                else if (Gameplay.WandererCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.wanderersilksteal.Value;

                    // Adds wanderer focus bonus, if applicable
                    if (__instance.IsWandererLucky)
                    {
                        Plugin.silkCache += Plugin.wandererfocusbonus.Value;
                    }
                }
                else if (Gameplay.WitchCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.witchsilksteal.Value;
                }
                else if (Gameplay.WarriorCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.beastsilksteal.Value;

                    // Adds beast bind bonus, if applicable
                    if (__instance.WarriorState.IsInRageMode)
                    {
                        Plugin.silkCache += Plugin.beastbindbonus.Value;
                    }
                }
                else if (Gameplay.ToolmasterCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.architectsilksteal.Value;
                }
                else if (Gameplay.SpellCrest.IsEquipped)
                {
                    Plugin.silkCache += Plugin.shamansilksteal.Value;
                }

                Plugin.consoleLogger.LogInfo($"Cache updated to {(Plugin.silkCache)}% of a silk strand");

                // Adds the corresponding silk when spilling over 100% of the silk cache (a silk strand worthy) to the player and removes its percentage number from the cache
                if (Plugin.silkCache >= 100)
                {
                    int silkMultiplier = (int)Math.Floor((((double)Plugin.silkCache)) / 100);
                    __instance.AddSilk(silkMultiplier, true);
                    Plugin.silkCache -= (silkMultiplier * 100);
                }
            }
        }
    }
}