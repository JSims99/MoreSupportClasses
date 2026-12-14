
using System;
using System.Reflection;
using System.Linq;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.Shielding
{
    public class ShieldNPCDamageHooks : ModSystem
    {
        private ILHook strikeHook;
        private ILHook damageCalculationHook;
        private ILHook lifeRegenHook;
        private static FieldInfo hitModifierEventField;
        private static bool deductionMatched, calculationMatched;
        internal static bool HealthHookInstalled => deductionMatched && calculationMatched;

        public override void Load()
        {
            deductionMatched = calculationMatched = false;

            var strikeMethod = typeof(NPC).GetMethod(
                nameof(NPC.StrikeNPC),
                new Type[]
                {
                    typeof(NPC.HitInfo),
                    typeof(bool),
                    typeof(bool)
                }
            );

            if (strikeMethod == null)
            {
                Mod.Logger.Warn(
                    "[NPC Shielding] StrikeNPC not found."
                );

                return;
            }

            strikeHook = new ILHook(
                strikeMethod,
                ModifyHealthDeduction
            );


            hitModifierEventField =
                typeof(NPC.HitModifiers).GetField(
                    "ModifyHitInfo",
                    BindingFlags.Instance |
                    BindingFlags.NonPublic
                );

            var damageMethod =
                typeof(NPC.HitModifiers).GetMethod(
                    nameof(NPC.HitModifiers.ToHitInfo),
                    new Type[]
                    {
            typeof(float),
            typeof(bool),
            typeof(float),
            typeof(bool),
            typeof(float)
                    }
                );

            if (damageMethod == null ||
                hitModifierEventField == null ||
                !deductionMatched)
            {
                Mod.Logger.Warn(
                    "[NPC Shielding] Shared damage " +
                    "calculation unavailable."
                );

                return;
            }

            damageCalculationHook = new ILHook(
                damageMethod,
                ModifyDamageCalculation
            );
            var lifeRegenMethod = typeof(NPC).GetMethod(
                "UpdateNPC_BuffApplyDOTs",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic,
                null,
                Type.EmptyTypes,
                null
            );

            if (lifeRegenMethod == null)
            {
                Mod.Logger.Warn(
                    "[NPC Shielding] Life regeneration " +
                    "method not found."
                );

                return;
            }

            lifeRegenHook = new ILHook(
                lifeRegenMethod,
                ModifyLifeRegenDamage
            );
        }

        public override void Unload()
        {
            lifeRegenHook?.Dispose();
            lifeRegenHook = null;
            damageCalculationHook?.Dispose();
            damageCalculationHook = null;
            strikeHook?.Dispose();
            strikeHook = null;

            deductionMatched = calculationMatched = false;
            hitModifierEventField = null;
        }

        private void ModifyLifeRegenDamage(ILContext il)
        {
            bool installed = ShieldCombatTextHooks.HookLifeRegenDamage<NPC>(
                il, nameof(NPC.life), 2, AbsorbLifeRegenDamage,
                out int deductions, out int textHooks);
            Mod.Logger.Info($"[NPC Shielding] Life regeneration matched deductions: {deductions}");
            Mod.Logger.Info($"[NPC Shielding] DoT combat text hooks: {textHooks}");
            if (!installed)
                Mod.Logger.Warn("[NPC Shielding] DoT shielding disabled: unexpected IL layout.");
        }

        private static int AbsorbLifeRegenDamage(int damage, NPC npc)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || damage <= 0 || !npc.active || !npc.friendly || npc.life <= 0 || npc.immortal || npc.realLife >= 0)
                return damage;
            return damage - ShieldSystem.AbsorbDamage(npc, damage, damageOverTime: true);
        }


        private void ModifyHealthDeduction(ILContext il)
        {
            deductionMatched = false;
            if (il.Body.Instructions.Count(ShieldCombatTextHooks.IsIntegerCombatText) != 2)
            {
                Mod.Logger.Warn("[NPC Shielding] Direct shielding disabled: unexpected combat text layout.");
                return;
            }
            ILCursor cursor = new ILCursor(il);

            if (!cursor.TryGotoNext(
                MoveType.Before,

                instruction => instruction.MatchLdarg(0),

                instruction => instruction.MatchLdarg(0),

                instruction => instruction.MatchLdfld<NPC>(
                    nameof(NPC.life)
                ),

                instruction => instruction.MatchLdloc(1),

                instruction =>
                    instruction.OpCode == OpCodes.Conv_I4,

                instruction => instruction.MatchSub(),

                instruction => instruction.MatchStfld<NPC>(
                    nameof(NPC.life)
                )))
            {
                Mod.Logger.Warn(
                    "[NPC Shielding] Ordinary health " +
                    "deduction pattern not found."
                );

                return;
            }

            // Move directly before the subtraction.
            cursor.Index += 5;

            cursor.Emit(OpCodes.Ldarg_0);
            cursor.Emit(OpCodes.Ldarg_1);

            cursor.EmitDelegate<
                Func<int, NPC, NPC.HitInfo, int>
            >(GetHealthDamage);


            Mod.Logger.Info(
                "[NPC Shielding] Health deduction hook installed."
            );
            int textHooks =
            ShieldCombatTextHooks.HookDamageText<NPC>(il, ShowDirectDamageText);

            deductionMatched = textHooks == 2;
            Mod.Logger.Info(
                $"[NPC Shielding] Direct combat text hooks: {textHooks}");
        }

        private static int GetHealthDamage(int damage, NPC npc, NPC.HitInfo hit)
        {
            if (!HealthHookInstalled || Main.netMode == NetmodeID.MultiplayerClient ||
                !npc.active || !npc.friendly || npc.realLife >= 0 ||
                !npc.TryGetGlobalNPC<ShieldNPC>(out var shieldNPC))
                return damage;

            int pending = shieldNPC.PendingAbsorption;
            bool fullyAbsorbed = shieldNPC.FullyAbsorbed;
            shieldNPC.ResetHitState();
            if (hit.InstantKill || pending <= 0)
                return damage;
            int absorbed = ShieldSystem.AbsorbDamage(npc, pending);
            return fullyAbsorbed && absorbed == pending ? 0 : damage;
        }

        private delegate void PrepareShieldCalculation(
            ref NPC.HitModifiers modifiers,
            float baseDamage
        );

        private static void PrepareShieldedHit(
            ref NPC.HitModifiers modifiers,
            float baseDamage)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            if (!HealthHookInstalled || hitModifierEventField == null)
                return;

            var callbacks = hitModifierEventField.GetValue(
                modifiers
            ) as Delegate;

            if (callbacks == null)
                return;

            ShieldNPC.ShieldHitContext context = null;

            foreach (Delegate callback in
                callbacks.GetInvocationList())
            {
                if (callback.Target is
                    ShieldNPC.ShieldHitContext shieldContext)
                {
                    context = shieldContext;
                    break;
                }
            }

            if (context == null)
                return;

            NPC npc = context.Target;

            if (!npc.active ||
                !npc.friendly ||
                npc.realLife >= 0)
            {
                return;
            }

            if (!npc.TryGetGlobalNPC<ShieldNPC>(
                out var shieldNPC))
            {
                return;
            }

            shieldNPC.ResetHitState();

            ShieldCollection shields = shieldNPC.Shields;

            if (shields?.HasShield != true)
                return;

            shields.Update(Main.GameUpdateCount);

            if (!shields.HasShield)
                return;

            int originalDamage = Math.Max(
                1,
                (int)modifiers.SourceDamage.ApplyTo(
                    baseDamage
                )
            );

            int absorption = Math.Min(
                originalDamage,
                shields.TotalShield
            );

            bool fullyAbsorbed =
                absorption >= originalDamage;

            context.OriginalDamage = originalDamage;
            context.Absorption = absorption;
            context.FullyAbsorbed = fullyAbsorbed;

            modifiers.SourceDamage.Flat -= absorption;

            if (fullyAbsorbed)
                modifiers.SetMaxDamage(1);
        }

        private void ModifyDamageCalculation(ILContext il)
        {
            ILCursor cursor = new ILCursor(il);

            // Insert our calculation at the beginning
            // of ToHitInfo().
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.Emit(OpCodes.Ldarg_1);

            cursor.EmitDelegate<PrepareShieldCalculation>(
                PrepareShieldedHit
            );

            calculationMatched = true;
            Mod.Logger.Info(
                "[NPC Shielding] Shared damage " +
                "calculation hook installed."
            );
        }

        private static int ShowDirectDamageText(
            Rectangle location,
            Color color,
            int amount,
            bool dramatic,
            bool dot,
            NPC npc)
        {
            if (HealthHookInstalled && Main.netMode != NetmodeID.MultiplayerClient &&
                npc.active &&
                npc.friendly &&
                npc.realLife < 0 &&
                npc.TryGetGlobalNPC<ShieldNPC>(
                    out var shieldNPC))
            {
                if (shieldNPC.FullyAbsorbed)
                    amount = 0;
            }

            return ShieldCombatTextHooks.ShowHealthDamage(
                location,
                color,
                amount,
                dramatic,
                dot
            );
        }
    }
}
