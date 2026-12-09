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
        private const string Version = "1.0.2";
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
                var boarBreeding = boar.GetComponent<Procreation>();
                var boarGrowth = boarBreeding && boarBreeding.m_offspring
                    ? boarBreeding.m_offspring.GetComponent<Growup>()
                    : null;
                var carrotItem = carrot.GetComponent<ItemDrop>();
                if (!wildAI || !wildCharacter || !boarBreeding ||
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
                    ConfigureAdult(adult, carrotItem, prefabs);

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

        private static void ConfigureAdult(GameObject adult, ItemDrop carrot, List<GameObject> prefabs)
        {
            var tameable = adult.AddComponent<Tameable>();
            // Keep the feeding interval for hares that already have a saved feeding timestamp.
            tameable.m_fedDuration = 600f;
            SetEffect(tameable.m_tamedEffect, "fx_creature_tamed", prefabs);
            SetEffect(tameable.m_sootheEffect, "vfx_creature_soothed", prefabs);
            adult.AddComponent<HareFeeding>().SetFood(carrot);
        }

        private static void SetEffect(EffectList effect, string name, List<GameObject> prefabs)
        {
            GameObject prefab = prefabs.Find(candidate => candidate && candidate.name == name);
            if (prefab)
                effect.m_effectPrefabs = new[] { new EffectList.EffectData { m_prefab = prefab } };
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
    }
}
