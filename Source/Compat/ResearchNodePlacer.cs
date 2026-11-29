using UnityEngine;
using Verse;

namespace RimMarket.Compat
{
	[StaticConstructorOnStartup]
	public static class ResearchNodePlacer
	{
		private const float RoomX = 0.85f;
		private const float RoomY = 0.65f;
		private const float Step = 0.1f;
		private const int MaxSteps = 40;

		static ResearchNodePlacer()
		{
			ResearchProjectDef mine = RimMarketDefOf.RimMarket_MarketStalls;
			if (mine == null) return;
			float start = mine.researchViewY;
			int steps = 0;
			while (steps < MaxSteps && Crowded(mine, start + steps * Step)) steps++;
			if (steps == 0 || steps >= MaxSteps) return;
			mine.researchViewY = start + steps * Step;
			ResearchProjectDef.GenerateNonOverlappingCoordinates();
		}

		private static bool Crowded(ResearchProjectDef mine, float y)
		{
			foreach (ResearchProjectDef other in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
			{
				if (other == mine || other.tab != mine.tab) continue;
				if (Mathf.Abs(other.researchViewX - mine.researchViewX) < RoomX && Mathf.Abs(other.researchViewY - y) < RoomY) return true;
			}
			return false;
		}
	}
}
