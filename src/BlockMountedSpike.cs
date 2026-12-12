using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace StabilitySpikes
{
    public sealed class BlockMountedSpike : Block
    {
        private string UprightCode => Attributes?["uprightCode"].AsString() ?? Code.Path;

        public override bool DoPlaceBlock(IWorldAccessor world, IPlayer byPlayer, BlockSelection selection, ItemStack stack)
        {
            string code = selection.Face == BlockFacing.UP ? UprightCode : $"{UprightCode}-mounted-{selection.Face.Code}";
            if (world.GetBlock(new AssetLocation(Code.Domain, code)) is not BlockMountedSpike mounted)
                return false;
            return mounted.PlaceExact(world, byPlayer, selection, stack);
        }

        private bool PlaceExact(IWorldAccessor world, IPlayer player, BlockSelection selection, ItemStack stack)
            => base.DoPlaceBlock(world, player, selection, stack);

        public override ItemStack OnPickBlock(IWorldAccessor world, BlockPos pos)
            => new ItemStack(world.GetBlock(new AssetLocation(Code.Domain, UprightCode)) ?? this);
    }
}
