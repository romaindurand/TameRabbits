using UnityEngine;

namespace TameRabbits
{
    internal static class Breeding
    {
        internal static void Configure(Procreation hare, Procreation boar, GameObject offspring)
        {
            hare.m_maxCreatures = boar.m_maxCreatures * 2;
            hare.m_totalCheckRange = boar.m_totalCheckRange;
            hare.m_partnerCheckRange = boar.m_partnerCheckRange;
            hare.m_updateInterval = boar.m_updateInterval;
            hare.m_pregnancyChance = boar.m_pregnancyChance;
            hare.m_pregnancyDuration = boar.m_pregnancyDuration;
            hare.m_requiredLovePoints = boar.m_requiredLovePoints;
            hare.m_minOffspringLevel = boar.m_minOffspringLevel;
            hare.m_offspring = offspring;
            hare.m_spawnOffset = boar.m_spawnOffset;
            hare.m_spawnOffsetMax = boar.m_spawnOffsetMax;
            hare.m_spawnRandomDirection = boar.m_spawnRandomDirection;
            hare.m_birthEffects = boar.m_birthEffects;
            hare.m_loveEffects = boar.m_loveEffects;
        }
    }
}
