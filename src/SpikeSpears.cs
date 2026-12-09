using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

namespace StabilitySpikes;

internal enum SpearPolarity { None, Stable, Unstable }

internal sealed class SpikeSpearCombat : System.IDisposable
{
    private readonly Harmony harmony = new("stabilityspikes.spear-combat");
    private static TagSetFast rustCreatures;

    internal SpikeSpearCombat(ICoreServerAPI api)
    {
        rustCreatures = api.EntityTagRegistry.CreateTagSet((System.Collections.Generic.IEnumerable<string>)["rust-creature"]);
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Entity), nameof(Entity.ReceiveDamage)),
            prefix: new HarmonyMethod(typeof(SpikeSpearCombat), nameof(BeforeDamage)));
    }

    internal static SpearPolarity Polarity(ItemSlot slot) => Polarity(slot?.Itemstack);
    private static SpearPolarity Polarity(ItemStack stack) => stack?.Collectible?.Code switch
    {
        { Domain: "stabilityspikes", Path: "spikespear-stable" } => SpearPolarity.Stable,
        { Domain: "stabilityspikes", Path: "spikespear-unstable" } => SpearPolarity.Unstable,
        _ => SpearPolarity.None
    };

    private static void BeforeDamage(Entity __instance, DamageSource __0, ref float __1)
    {
        if (__instance.World.Side != EnumAppSide.Server ||
            __0?.Type is not (EnumDamageType.BluntAttack or EnumDamageType.PiercingAttack or EnumDamageType.SlashingAttack))
            return;

        var polarity = __0.SourceEntity switch
        {
            IProjectile projectile => Polarity(projectile.ProjectileStack),
            EntityPlayer source => Polarity(source.RightHandItemSlot),
            _ when __0.GetCauseEntity() is EntityPlayer attacker && __0.Source == EnumDamageSource.Player
                => Polarity(attacker.RightHandItemSlot),
            _ => SpearPolarity.None
        };
        bool opposite = polarity switch
        {
            SpearPolarity.Stable => __instance.Properties.Tags.Overlaps(rustCreatures) ||
                __instance.Code is { Domain: "retrotale", Path: "bulk" },
            SpearPolarity.Unstable => __instance.Code is
                { Domain: "standresolute", Path: "valkoyev" or "archvalkoyev" or "tungster" } or
                { Domain: "retrotale", Path: "resolute-valkoyev" or "archvalkoyev" or "tungster" },
            _ => false
        };
        if (opposite) __1 *= 3;
    }

    public void Dispose() => harmony.UnpatchAll(harmony.Id);
}
