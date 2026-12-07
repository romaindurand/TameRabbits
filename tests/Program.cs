using System;
using System.Runtime.CompilerServices;
using TameRabbits;

var boar = (Procreation)RuntimeHelpers.GetUninitializedObject(typeof(Procreation));
var hare = (Procreation)RuntimeHelpers.GetUninitializedObject(typeof(Procreation));
boar.m_maxCreatures = 5;
boar.m_totalCheckRange = 10f;
boar.m_partnerCheckRange = 3f;
boar.m_updateInterval = 30f;
boar.m_pregnancyChance = 0.33f;
boar.m_pregnancyDuration = 60f;
boar.m_requiredLovePoints = 3;

Breeding.Configure(hare, boar, null);

if (hare.m_maxCreatures != 10 || boar.m_maxCreatures != 5)
    throw new InvalidOperationException("Hares must have twice the boar cap without changing boars.");
if (hare.m_totalCheckRange != 10f || hare.m_partnerCheckRange != 3f)
    throw new InvalidOperationException("Hares must use the native boar breeding distances.");
if (hare.m_updateInterval != 30f || hare.m_pregnancyChance != 0.33f ||
    hare.m_pregnancyDuration != 60f || hare.m_requiredLovePoints != 3)
    throw new InvalidOperationException("Hares must use the native boar breeding cadence.");

boar.m_maxCreatures = 7;
Breeding.Configure(hare, boar, null);
if (hare.m_maxCreatures != 14)
    throw new InvalidOperationException("The hare cap must be derived from the active boar prefab.");

System.Console.WriteLine("Breeding checks passed.");
