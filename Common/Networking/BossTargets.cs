using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
namespace MoreSupportClasses.Common.Networking
{
    public class BossTargets : ModSystem
    {
        private static readonly byte[] counts=new byte[Main.maxPlayers];
        private static readonly byte[] next=new byte[Main.maxPlayers];
        internal static int Count(int i)=> (uint)i<(uint)counts.Length?counts[i]:0;
        public override void PostUpdateEverything(){
            if(Main.netMode==NetmodeID.MultiplayerClient || Main.GameUpdateCount%15UL!=0)return;
            Array.Clear(next,0,next.Length);
            foreach(NPC npc in Main.ActiveNPCs){if(!npc.boss||!npc.HasPlayerTarget||!npc.HasValidTarget||npc.realLife>=0&&npc.realLife!=npc.whoAmI)continue;int i=npc.target;if((uint)i<(uint)next.Length&&Main.player[i].active&&!Main.player[i].dead&&next[i]<255)next[i]++;}
            bool changed=false;for(int i=0;i<counts.Length;i++){if(counts[i]!=next[i])changed=true;counts[i]=next[i];}
            if(Main.netMode==NetmodeID.Server&&(changed||Main.GameUpdateCount%120UL==0))Send();
        }
        private static void Send(){var p=AbilityPackets.Create(AbilityPackets.PacketKind.BossTargets);int n=0;for(int i=0;i<counts.Length;i++)if(counts[i]>0)n++;p.Write((short)n);for(int i=0;i<counts.Length;i++)if(counts[i]>0){p.Write((short)i);p.Write(ConnectionState.GetLife(i));p.Write(counts[i]);}p.Send();}
        internal static void Handle(BinaryReader r){if(Main.netMode!=NetmodeID.MultiplayerClient)return;int n=r.ReadInt16();if(n<0||n>counts.Length)return;Array.Clear(next,0,next.Length);for(int j=0;j<n;j++){int i=r.ReadInt16();ulong life=r.ReadUInt64();byte count=r.ReadByte();if((uint)i<(uint)next.Length&&life!=0&&ConnectionState.GetTargetLife(Main.player[i])==life)next[i]=count;}Array.Copy(next,counts,counts.Length);}
        public override void OnWorldUnload(){Array.Clear(counts,0,counts.Length);Array.Clear(next,0,next.Length);}
    }
}
