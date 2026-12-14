using System.IO;
using Terraria.ModLoader;
using MoreSupportClasses.Common.Networking;

namespace MoreSupportClasses
{
    public class MoreSupportClasses : Mod
    {
        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            AbilityPackets.Handle(reader, whoAmI);
        }
    }
}
