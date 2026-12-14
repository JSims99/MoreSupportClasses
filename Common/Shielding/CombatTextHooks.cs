using System;
using System.Collections.Generic;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Mono.Cecil;
using Microsoft.Xna.Framework;
using Terraria;

namespace MoreSupportClasses.Common.Shielding
{
    internal static class ShieldCombatTextHooks
    {
        internal static int ShowHealthDamage(
            Rectangle location,
            Color color,
            int amount,
            bool dramatic,
            bool dot)
        {
            if (amount <= 0)
                return Main.maxCombatText;

            return CombatText.NewText(
                location,
                color,
                amount,
                dramatic,
                dot
            );
        }

        internal static int HookDamageText<T>(
            ILContext il,
            Func<Rectangle, Color, int, bool, bool, T, int> handler)
            where T : Entity
        {
            ILCursor cursor = new ILCursor(il);

            int matches = 0;

            while (cursor.TryGotoNext(
                MoveType.Before,
                instruction =>
                    instruction.Operand is
                        Mono.Cecil.MethodReference method &&
                    method.DeclaringType.FullName ==
                        typeof(CombatText).FullName &&
                    method.Name == nameof(CombatText.NewText) &&
                    method.Parameters.Count == 5 &&
                    method.Parameters[2].ParameterType.FullName ==
                        "System.Int32"))
            {
                cursor.Remove();

                cursor.Emit(OpCodes.Ldarg_0);
                cursor.EmitDelegate(handler);

                matches++;
            }

            return matches;
        }

        // Match each health subtraction with its following native text call.
        // Do not edit the method if the known layout has changed.
        internal static bool HookLifeRegenDamage<T>(
            ILContext il, string healthField, int expected,
            Func<int, T, int> absorb, out int deductions, out int texts)
            where T : Entity
        {
            var subtractionSites = new List<Instruction>();
            var textSites = new List<Instruction>();
            bool awaitingText = false;
            bool ordered = true;
            foreach (Instruction instruction in il.Body.Instructions)
            {
                if (instruction.MatchSub() && instruction.Next != null &&
                    instruction.Next.MatchStfld<T>(healthField))
                {
                    if (awaitingText) ordered = false;
                    awaitingText = true;
                    subtractionSites.Add(instruction);
                }
                else if (IsIntegerCombatText(instruction))
                {
                    if (!awaitingText) ordered = false;
                    awaitingText = false;
                    textSites.Add(instruction);
                }
            }
            deductions = subtractionSites.Count;
            texts = textSites.Count;
            if (!ordered || awaitingText || deductions != expected || texts != expected)
                return false;

            var originalDamage = new VariableDefinition(il.Body.Method.Module.TypeSystem.Int32);
            var remainingDamage = new VariableDefinition(il.Body.Method.Module.TypeSystem.Int32);
            il.Body.Variables.Add(originalDamage);
            il.Body.Variables.Add(remainingDamage);
            ILCursor cursor = new ILCursor(il);
            for (int i = 0; i < expected; i++)
            {
                cursor.Goto(subtractionSites[i], MoveType.Before);
                cursor.Emit(OpCodes.Dup);
                cursor.Emit(OpCodes.Stloc, originalDamage);
                cursor.Emit(OpCodes.Ldarg_0);
                cursor.EmitDelegate(absorb);
                cursor.Emit(OpCodes.Dup);
                cursor.Emit(OpCodes.Stloc, remainingDamage);

                cursor.Goto(textSites[i], MoveType.Before);
                cursor.Remove();
                cursor.Emit(OpCodes.Ldloc, originalDamage);
                cursor.Emit(OpCodes.Ldloc, remainingDamage);
                cursor.EmitDelegate<Func<Rectangle, Color, int, bool, bool, int, int, int>>(
                    (location, color, amount, dramatic, dot, original, remaining) =>
                        original == remaining
                            ? CombatText.NewText(location, color, amount, dramatic, dot)
                            : ShowHealthDamage(location, color, remaining, dramatic, dot));
            }
            return true;
        }

        internal static bool IsIntegerCombatText(Instruction instruction) =>
            instruction.Operand is MethodReference method &&
            method.DeclaringType.FullName == typeof(CombatText).FullName &&
            method.Name == nameof(CombatText.NewText) &&
            method.Parameters.Count == 5 &&
            method.Parameters[2].ParameterType.FullName == "System.Int32";
    }
}
