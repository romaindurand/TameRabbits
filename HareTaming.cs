using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace TameRabbits
{
    [HarmonyPatch]
    internal static class HareTaming
    {
        private static readonly AccessTools.FieldRef<Tameable, MonsterAI> MonsterAIField =
            AccessTools.FieldRefAccess<Tameable, MonsterAI>("m_monsterAI");
        private static readonly AccessTools.FieldRef<AnimalAI, Character> AnimalTarget =
            AccessTools.FieldRefAccess<AnimalAI, Character>("m_target");
        private static readonly Action<AnimalAI, bool> SetAnimalAlerted =
            AccessTools.MethodDelegate<Action<AnimalAI, bool>>(
                AccessTools.Method(typeof(AnimalAI), "SetAlerted"));

        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Tameable), "TamingUpdate");
            yield return AccessTools.Method(typeof(Tameable), "Tame");
            yield return AccessTools.Method(typeof(Tameable), nameof(Tameable.GetStatusString));
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            // These native methods use MonsterAI to read fear and finish taming. Keep the rest of
            // their flow, including saved timers and effects, for both hares and other creatures.
            FieldInfo ai = AccessTools.Field(typeof(Tameable), "m_monsterAI");
            var replacements = new Dictionary<MemberInfo, MethodInfo>
            {
                { ai, AccessTools.Method(typeof(HareTaming), nameof(GetTamingAI)) },
                { AccessTools.Method(typeof(MonsterAI), nameof(MonsterAI.MakeTame)),
                    AccessTools.Method(typeof(HareTaming), nameof(MakeTame)) },
                { AccessTools.Method(typeof(MonsterAI), nameof(MonsterAI.SetDespawnInDay)),
                    AccessTools.Method(typeof(HareTaming), nameof(SetDespawnInDay)) },
                { AccessTools.Method(typeof(MonsterAI), nameof(MonsterAI.SetEventCreature)),
                    AccessTools.Method(typeof(HareTaming), nameof(SetEventCreature)) }
            };

            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.operand is MemberInfo member && replacements.TryGetValue(member, out MethodInfo replacement))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                }

                yield return instruction;
            }
        }

        private static BaseAI GetTamingAI(Tameable tameable)
        {
            if (tameable.TryGetComponent<HareFeeding>(out _))
                return tameable.GetComponent<AnimalAI>();

            return MonsterAIField(tameable);
        }

        private static void MakeTame(BaseAI ai)
        {
            if (ai is MonsterAI monster)
            {
                monster.MakeTame();
                return;
            }

            var animal = (AnimalAI)ai;
            animal.GetComponent<Character>().SetTamed(true);
            SetAnimalAlerted(animal, false);
            AnimalTarget(animal) = null;
        }

        private static void SetDespawnInDay(BaseAI ai, bool value)
        {
            if (ai is MonsterAI monster)
                monster.SetDespawnInDay(value);
        }

        private static void SetEventCreature(BaseAI ai, bool value)
        {
            if (ai is MonsterAI monster)
                monster.SetEventCreature(value);
        }
    }
}
