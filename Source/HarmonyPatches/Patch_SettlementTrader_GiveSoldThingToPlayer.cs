using HarmonyLib;
using RimMarket.Away;
using RimWorld.Planet;
using Verse;

namespace RimMarket.HarmonyPatches
{
	[HarmonyPatch(typeof(Settlement_TraderTracker), nameof(Settlement_TraderTracker.GiveSoldThingToPlayer))]
	public static class Patch_SettlementTrader_GiveSoldThingToPlayer
	{
		public static void Prefix(Thing toGive, Pawn playerNegotiator)
		{
			AwayStallUtility.Notify_Buying(playerNegotiator?.GetCaravan(), toGive);
		}
	}
}
