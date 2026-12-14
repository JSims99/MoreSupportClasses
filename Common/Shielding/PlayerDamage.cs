
using System;
using System.Reflection;
using System.Linq;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.Shielding
{
    public class ShieldDamageHooks : ModSystem
    {
        private static bool calculationMatched, deductionMatched;
        private static bool DirectReady => calculationMatched && deductionMatched;
        private ILHook damageCalculationHook;
        private ILHook healthDeductionHook;
        private ILHook lifeRegenHook;

        public override void Load()
        {
            calculationMatched = deductionMatched = false;
            var hurtMethod = typeof(Player).GetMethod(
                nameof(Player.Hurt),
                new Type[]
                {
            typeof(PlayerDeathReason),
            typeof(int),
            typeof(int),
            typeof(Player.HurtInfo).MakeByRefType(),
            typeof(bool),
            typeof(bool),
            typeof(int),
            typeof(bool),
            typeof(float),
            typeof(float),
            typeof(float)
                }
            );

            var healthMethod = typeof(Player).GetMethod(
                nameof(Player.Hurt),
                new Type[]
                {
            typeof(Player.HurtInfo),
            typeof(bool)
                }
            );

            if (hurtMethod == null)
            {
                Mod.Logger.Warn(
                    "[Shielding] Player.Hurt method not found."
                );

                return;
            }

            if (healthMethod == null)
            {
                Mod.Logger.Warn(
                    "[Shielding] Health deduction method not found."
                );

                return;
            }

            // Register damage calculation hook.
            damageCalculationHook = new ILHook(
                hurtMethod,
                ModifyDamageCalculation
            );

            // Register health deduction hook.
            healthDeductionHook = new ILHook(
                healthMethod,
                ModifyHealthDeduction
            );
            var lifeRegenMethod = typeof(Player).GetMethod(
            "UpdateLifeRegen",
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
                    "[Shielding] Life regeneration method not found."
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
            calculationMatched = deductionMatched = false;
            lifeRegenHook?.Dispose();
            lifeRegenHook = null;

            healthDeductionHook?.Dispose();
            healthDeductionHook = null;

            damageCalculationHook?.Dispose();
            damageCalculationHook = null;
        }

        private delegate Player.HurtInfo ShieldCalculation(
            ref Player.HurtModifiers modifiers,
            int damage,
            int defense,
            float defenseEffectiveness,
            float knockback,
            bool knockbackImmune,
            Player player
        );

        private void ModifyDamageCalculation(ILContext il)
        {
            calculationMatched = false;
            if (il.Body.Instructions.Count(i => i.MatchCall<Player.HurtModifiers>(nameof(Player.HurtModifiers.ToHurtInfo))) != 1)
            {
                Mod.Logger.Warn("[Shielding] Direct shielding disabled: unexpected calculation layout.");
                return;
            }
            ILCursor cursor = new ILCursor(il);

            if (!cursor.TryGotoNext(
                MoveType.Before,
                instruction =>
                    instruction.MatchCall<Player.HurtModifiers>(
                        nameof(Player.HurtModifiers.ToHurtInfo)
                    )))
            {
                Mod.Logger.Warn(
                    "[Shielding] Damage calculation hook failed."
                );

                return;
            }

            calculationMatched = true;
            // Replace only the ToHurtInfo call.
            cursor.Remove();

            // Add the player to the existing arguments.
            cursor.Emit(OpCodes.Ldarg_0);

            cursor.EmitDelegate<ShieldCalculation>(
                CalculateShieldedHit
            );

            Mod.Logger.Info(
                "[Shielding] Damage calculation hook installed."
            );
        }


        private void ModifyHealthDeduction(ILContext il)
        {
            deductionMatched = false;
            if (il.Body.Instructions.Count(ShieldCombatTextHooks.IsIntegerCombatText) != 1)
            {
                Mod.Logger.Warn("[Shielding] Direct shielding disabled: unexpected combat text layout.");
                return;
            }
            ILCursor cursor = new ILCursor(il);

            if (!cursor.TryGotoNext(
                MoveType.Before,
                instruction => instruction.MatchSub(),
                instruction => instruction.MatchStfld<Player>(
                    nameof(Player.statLife)
                )))
            {
                Mod.Logger.Warn(
                    "[Shielding] Health deduction hook failed. " +
                    "Expected subtraction not found."
                );

                return;
            }

            cursor.Emit(OpCodes.Ldarg_0);

            cursor.EmitDelegate<Func<int, Player, int>>(
                GetHealthDamage
            );

            Mod.Logger.Info(
                "[Shielding] Health deduction hook installed."
            );

            // Register the direct damage combat text hook.
            int textHooks =
                ShieldCombatTextHooks.HookDamageText<Player>(
                    il,
                    ShowDirectDamageText
                );

            deductionMatched = textHooks == 1;
            Mod.Logger.Info(
                $"[Shielding] Direct combat text hooks: {textHooks}"
            );
        }

        private void ModifyLifeRegenDamage(ILContext il)
        {
            bool installed = ShieldCombatTextHooks.HookLifeRegenDamage<Player>(
                il, nameof(Player.statLife), 6, AbsorbLifeRegenDamage,
                out int deductions, out int textHooks);
            Mod.Logger.Info($"[Shielding] Life regeneration matched deductions: {deductions}");
            Mod.Logger.Info($"[Shielding] DoT combat text hooks: {textHooks}");
            if (!installed)
                Mod.Logger.Warn("[Shielding] DoT shielding disabled: unexpected IL layout.");
        }
        private static int AbsorbLifeRegenDamage(int damage, Player player)
        {
            if (!ShieldSystem.CanIntercept(player) || damage <= 0 || player.dead)
                return damage;
            return damage - ShieldSystem.AbsorbDamage(player, damage, damageOverTime: true);
        }

        private static int GetHealthDamage(int damage, Player player)
        {
            if (!DirectReady || !ShieldSystem.CanIntercept(player))
                return damage;
            return player.GetModPlayer<ShieldPlayer>().FullyAbsorbed ? 0 : damage;
        }


        private static Player.HurtInfo CalculateShieldedHit(
            ref Player.HurtModifiers modifiers,
            int damage,
            int defense,
            float defenseEffectiveness,
            float knockback,
            bool knockbackImmune,
            Player player)
        {
            if (!DirectReady || !ShieldSystem.CanIntercept(player))
            {
                return modifiers.ToHurtInfo(
                    damage,
                    defense,
                    defenseEffectiveness,
                    knockback,
                    knockbackImmune
                );
            }

            ShieldPlayer shieldPlayer =
                player.GetModPlayer<ShieldPlayer>();

            shieldPlayer.ResetHitState();

            ShieldCollection shields = shieldPlayer.Shields;

            if (shields?.HasShield == true)
            {
                shields.Update(Main.GameUpdateCount);

                if (shields.HasShield)
                {
                    int originalDamage = Math.Max(
                        1,
                        (int)modifiers.SourceDamage.ApplyTo(damage)
                    );

                    int absorption = Math.Min(
                        originalDamage,
                        shields.TotalShield
                    );

                    bool fullyAbsorbed =
                        absorption >= originalDamage;

                    shieldPlayer.PrepareAbsorption(
                        absorption,
                        fullyAbsorbed
                    );

                    modifiers.SourceDamage.Flat -= absorption;

                    if (fullyAbsorbed)
                        modifiers.SetMaxDamage(1);

                    Player.HurtInfo shieldedHit =
                        modifiers.ToHurtInfo(
                            damage,
                            defense,
                            defenseEffectiveness,
                            knockback,
                            knockbackImmune
                        );

                    shieldedHit.SourceDamage = originalDamage;

                    if (shieldedHit.Cancelled)
                        shieldPlayer.ResetHitState();

                    return shieldedHit;
                }
            }

            return modifiers.ToHurtInfo(
                damage,
                defense,
                defenseEffectiveness,
                knockback,
                knockbackImmune
            );
        }

        private static int ShowDirectDamageText(
            Rectangle location,
            Color color,
            int amount,
            bool dramatic,
            bool dot,
            Player player)
        {
            if (DirectReady && ShieldSystem.CanIntercept(player))
            {
                ShieldPlayer shieldPlayer =
                    player.GetModPlayer<ShieldPlayer>();

                if (shieldPlayer.FullyAbsorbed)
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
