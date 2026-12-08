using System;
using System.Reflection;
using HarmonyLib;
using RimMarket.Market;
using RimWorld;
using Verse;

namespace RimMarket.HarmonyPatches
{
	[HarmonyPatch]
	public static class Patch_MarketTruce_Pawns
	{
		public static MethodBase TargetMethod() => ((Func<Thing, Thing, bool>)GenHostility.HostileTo).Method;

		public static void Postfix(Thing __0, Thing __1, ref bool __result)
		{
			if (__result && MarketTruce.Between(__0 as Pawn, __1 as Pawn)) __result = false;
		}
	}

	[HarmonyPatch]
	public static class Patch_MarketTruce_Faction
	{
		public static MethodBase TargetMethod() => ((Func<Thing, Faction, bool>)GenHostility.HostileTo).Method;

		public static void Postfix(Thing __0, Faction __1, ref bool __result)
		{
			if (__result && MarketTruce.Covers(__0 as Pawn, __1)) __result = false;
		}
	}

	[HarmonyPatch]
	public static class Patch_MarketTruce_Arrivals
	{
		public static MethodBase TargetMethod() => ((Func<Map, Faction, bool>)NeutralGroupIncidentUtility.AnyBlockingHostileLord).Method;

		public static void Postfix(Map __0, ref bool __result)
		{
			if (__result && MarketTruce.Holds(__0)) __result = false;
		}
	}
}
