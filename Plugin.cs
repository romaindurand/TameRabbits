using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TameRabbits
{
    [BepInPlugin(Guid, "TameRabbits", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Guid = "fr.romaindurand.tamerabbits";
        private const string Version = "1.0.1";
        private const string HareName = "Hare";
        private const string KitName = "TameRabbits_HareKit";

        private static ManualLogSource log;
        private Harmony harmony;

        private void Awake()
        {
            log = Logger;
            harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo($"TameRabbits {Version} loaded ({Guid}).");
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
        }

        [HarmonyPatch(typeof(ZNetScene), "Awake")]
        private static class RegisterHares
        {
            private static void Prefix(ZNetScene __instance)
            {
                List<GameObject> prefabs = __instance.m_prefabs;
                int hareIndex = prefabs.FindIndex(prefab => prefab && prefab.name == HareName);
                GameObject boar = prefabs.Find(prefab => prefab && prefab.name == "Boar");
                GameObject carrot = prefabs.Find(prefab => prefab && prefab.name == "Carrot");
                if (hareIndex < 0 || !boar || !carrot)
                {
                    log.LogWarning("Cannot configure hares. The scene is missing Hare, Boar, or Carrot.");
                    return;
                }

                GameObject wildHare = prefabs[hareIndex];
                var wildAI = wildHare.GetComponent<AnimalAI>();
                var wildCharacter = wildHare.GetComponent<Character>();
                var boarAI = boar.GetComponent<MonsterAI>();
                var boarTameable = boar.GetComponent<Tameable>();
                var boarBreeding = boar.GetComponent<Procreation>();
                var boarGrowth = boarBreeding && boarBreeding.m_offspring
                    ? boarBreeding.m_offspring.GetComponent<Growup>()
                    : null;
                var carrotItem = carrot.GetComponent<ItemDrop>();
                if (!wildAI || !wildCharacter || !boarAI || !boarTameable || !boarBreeding ||
                    !boarGrowth || !carrotItem || prefabs.Exists(prefab => prefab && prefab.name == KitName))
                {
                    log.LogWarning("Cannot configure hares. The creature components or kit prefab are incompatible.");
                    return;
                }

                // Keep templates inactive until Valheim instantiates them. Their activeSelf is true.
                var templates = new GameObject("TameRabbits prefabs");
                templates.SetActive(false);
                templates.transform.SetParent(__instance.transform, false);

                try
                {
                    var adult = Object.Instantiate(wildHare, templates.transform, false);
                    adult.name = HareName;
                    ConfigureAdult(adult, boarAI, boarTameable, carrotItem);

                    var kit = Object.Instantiate(wildHare, templates.transform, false);
                    kit.name = KitName;
                    kit.transform.localScale *= 0.65f;
                    var drops = kit.GetComponent<CharacterDrop>();
                    if (drops)
                        Object.DestroyImmediate(drops);

                    var growth = kit.AddComponent<Growup>();
                    growth.m_growTime = boarGrowth.m_growTime;
                    growth.m_inheritTame = boarGrowth.m_inheritTame;
                    growth.m_grownPrefab = adult;

                    var breeding = adult.AddComponent<Procreation>();
                    Breeding.Configure(breeding, boarBreeding, kit);

                    // Register under the vanilla adult name so existing hare ZDOs still resolve.
                    prefabs[hareIndex] = adult;
                    prefabs.Add(kit);
                    log.LogInfo($"Hare prefabs registered. Breeding threshold: {breeding.m_maxCreatures} in {breeding.m_totalCheckRange:g} m.");
                }
                catch (Exception exception)
                {
                    Object.Destroy(templates);
                    log.LogError($"Could not configure hares: {exception}");
                }
            }
        }

        private static void ConfigureAdult(GameObject adult, MonsterAI boarAI, Tameable boarTameable, ItemDrop carrot)
        {
            var animal = adult.GetComponent<AnimalAI>();
            string movement = JsonUtility.ToJson(animal);
            Object.DestroyImmediate(animal);

            // Unity requires CharacterDrop to be removed before its required Character.
            var drops = adult.GetComponent<CharacterDrop>();
            string dropSettings = drops ? JsonUtility.ToJson(drops) : null;
            if (drops)
                Object.DestroyImmediate(drops);

            // MonsterAI uses Humanoid to consume items. Keep the hare's Character settings.
            var character = adult.GetComponent<Character>();
            string appearance = JsonUtility.ToJson(character);
            Object.DestroyImmediate(character);
            if (character)
                throw new InvalidOperationException("Could not remove the original Character from the adult hare.");

            var humanoid = adult.AddComponent<Humanoid>();
            JsonUtility.FromJsonOverwrite(appearance, humanoid);
            humanoid.m_defaultItems = Array.Empty<GameObject>();
            humanoid.m_randomWeapon = Array.Empty<GameObject>();
            humanoid.m_randomArmor = Array.Empty<GameObject>();
            humanoid.m_randomShield = Array.Empty<GameObject>();
            humanoid.m_randomSets = Array.Empty<Humanoid.ItemSet>();
            humanoid.m_randomItems = Array.Empty<Humanoid.RandomItem>();

            if (dropSettings != null)
                JsonUtility.FromJsonOverwrite(dropSettings, adult.AddComponent<CharacterDrop>());

            var ai = adult.AddComponent<MonsterAI>();
            JsonUtility.FromJsonOverwrite(movement, ai);
            ai.m_alertRange = boarAI.m_alertRange;
            ai.m_fleeIfNotAlerted = boarAI.m_fleeIfNotAlerted;
            ai.m_fleeIfHurtWhenTargetCantBeReached = boarAI.m_fleeIfHurtWhenTargetCantBeReached;
            ai.m_attackPlayerObjects = false;
            ai.m_consumeItems = new List<ItemDrop> { carrot };
            ai.m_consumeRange = boarAI.m_consumeRange;
            ai.m_consumeSearchRange = boarAI.m_consumeSearchRange;
            ai.m_consumeSearchInterval = boarAI.m_consumeSearchInterval;

            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(boarTameable), adult.AddComponent<Tameable>());
        }

        [HarmonyPatch(typeof(SpawnSystem), "Spawn")]
        private static class SpawnAdult
        {
            private static void Prefix(ref SpawnSystem.SpawnData __0)
            {
                if (__0.m_prefab.name != HareName || !ZNetScene.instance)
                    return;

                // Biome spawn lists keep the original asset reference.
                GameObject adult = ZNetScene.instance.GetPrefab(HareName);
                if (!adult || adult == __0.m_prefab)
                    return;

                __0 = __0.Clone();
                __0.m_prefab = adult;
            }
        }

        [HarmonyPatch(typeof(ZSyncAnimation), nameof(ZSyncAnimation.SetBool), typeof(int), typeof(bool))]
        private static class HareBoolAnimation
        {
            private static readonly int Alert = Animator.StringToHash("alert");
            private static readonly int Sleeping = Animator.StringToHash("sleeping");

            private static bool Prefix(ZSyncAnimation __instance, int __0)
            {
                // The hare controller has neither of these MonsterAI animation parameters.
                if (__0 != Alert && __0 != Sleeping)
                    return true;

                string prefab = Utils.GetPrefabName(__instance.gameObject);
                return prefab != HareName && prefab != KitName;
            }
        }

        [HarmonyPatch(typeof(ZSyncAnimation), nameof(ZSyncAnimation.SetTrigger), typeof(string))]
        private static class HareEatingAnimation
        {
            private static bool Prefix(ZSyncAnimation __instance, string __0)
            {
                return __0 != "consume" || Utils.GetPrefabName(__instance.gameObject) != HareName;
            }
        }
    }
}
