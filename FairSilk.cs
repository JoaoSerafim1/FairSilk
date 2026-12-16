using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System;

namespace silksongfairsilk
{
    [BepInPlugin("com.yourname.silksong.fairsilk", "FairSilk", "0.0.5")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            Harmony.CreateAndPatchAll(typeof(NailSilk));
        }
    }

    //Nail Strike Silk Gain Patch Class
    public static class NailSilk
    {
        // Target class: HeroController SilkGain method with HitInstance parameter
        [HarmonyPatch(typeof(HeroController), nameof(HeroController.SilkGain), new Type[] { typeof(HitInstance) })]

        // Postfix runs immediately after the original AddSilk method finishes
        [HarmonyPostfix]
        public static void Postfix(HeroController __instance, HitInstance hitInstance)
        {
            switch (hitInstance.SilkGeneration)
            {
                // Checks if it's NOT the first hit, and if so, adds a certain amount of silk to the player's total
                case HitSilkGeneration.FirstHit:
                    if (!hitInstance.IsFirstHit)
                    {
                        __instance. AddSilk(1, heroEffect: false);
                    }
                    break;
                case HitSilkGeneration.Full:
                    break;
                case HitSilkGeneration.None:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}