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
        api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, GuardLostRelicsRigidity);
        rustCreatures = api.EntityTagRegistry.CreateTagSet((System.Collections.Generic.IEnumerable<string>)["rust-creature"]);
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Entity), nameof(Entity.ReceiveDamage)),
            prefix: new HarmonyMethod(typeof(SpikeSpearCombat), nameof(BeforeDamage)));
    }

    private void GuardLostRelicsRigidity()
    {
        var type = AccessTools.TypeByName("LostRelics.Rigidity");
        var holds = type == null ? null : AccessTools.DeclaredMethod(type, "Holds", [typeof(EntityPlayer)]);
        if (holds is { IsStatic: true, ReturnType: { } result } && result == typeof(bool))
            harmony.Patch(holds, prefix: new HarmonyMethod(typeof(SpikeSpearCombat), nameof(BeforeRigidityHolds)));
    }

    private static bool BeforeRigidityHolds(EntityPlayer __0, ref bool __result)
    {
        if (__0?.World?.PlayerByUid(__0.PlayerUID) is IServerPlayer
            { ConnectionState: EnumClientState.Playing, InventoryManager: not null }) return true;
        __result = false;
        return false;
    }

    internal static SpearPolarity Polarity(ItemSlot slot) => Polarity(slot?.Itemstack);
    private static SpearPolarity Polarity(ItemStack stack) => stack?.Collectible?.Code switch
    {
        { Domain: "stabilityspikes", Path: "spikespear-stable" or "spikespear-titanstable" } => SpearPolarity.Stable,
        { Domain: "stabilityspikes", Path: "spikespear-unstable" or "spikespear-titanunstable" } => SpearPolarity.Unstable,
        _ => SpearPolarity.None
    };

    private static void BeforeDamage(Entity __instance, DamageSource __0, ref float __1)
    {
        if (__instance.World.Side != EnumAppSide.Server ||
            __0?.Type is not (EnumDamageType.BluntAttack or EnumDamageType.PiercingAttack or EnumDamageType.SlashingAttack or EnumDamageType.Tearing))
            return;

        ItemStack spear = __0.SourceEntity switch
        {
            IProjectile projectile => projectile.ProjectileStack,
            EntityPlayer source => source.Player?.InventoryManager?.ActiveHotbarSlot?.Itemstack,
            _ when __0.GetCauseEntity() is EntityPlayer attacker && __0.Source == EnumDamageSource.Player
                => attacker.Player?.InventoryManager?.ActiveHotbarSlot?.Itemstack,
            _ => null
        };
        var polarity = Polarity(spear);
        bool opposite = polarity switch
        {
            SpearPolarity.Stable => __instance.Properties.Tags.Overlaps(rustCreatures) ||
                __instance.Code is { Domain: "retrotale", Path: "bulk" },
            SpearPolarity.Unstable => IsResoluteTarget(__instance.Code),
            _ => false
        };

        // Titanium spears hit much harder to begin with, so they double rather than triple.
        if (opposite) __1 *= spear.Collectible.Code.Path.StartsWith("spikespear-titan", System.StringComparison.Ordinal) ? 2 : 3;
    }

    internal static bool IsResoluteTarget(AssetLocation code) => code is
                { Domain: "standresolute", Path: "valkoyev" or "archvalkoyev" or "tungster" } or
                { Domain: "retrotale", Path: "resolute-valkoyev" or "archvalkoyev" or "tungster" } or
                { Domain: "rustremover", Path: "archvalkoyev-creation" or "archvalkoyev-light" or "archvalkoyev-life" or "archvalkoyev-time" };

    public void Dispose() => harmony.UnpatchAll(harmony.Id);
}
