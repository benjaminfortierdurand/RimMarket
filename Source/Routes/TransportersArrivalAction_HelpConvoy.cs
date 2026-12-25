using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimMarket.Routes
{
	public class TransportersArrivalAction_HelpConvoy : TransportersArrivalAction_FormCaravan
	{
		private TradeConvoy convoy;

		public TransportersArrivalAction_HelpConvoy()
		{
		}

		public TransportersArrivalAction_HelpConvoy(TradeConvoy convoy, bool shuttle) : base(shuttle ? "MessageShuttleArrived" : "MessageTransportPodsArrived")
		{
			this.convoy = convoy;
		}

		public override FloatMenuAcceptanceReport StillValid(IEnumerable<IThingHolder> pods, PlanetTile destinationTile)
		{
			FloatMenuAcceptanceReport report = base.StillValid(pods, destinationTile);
			if (!report) return report;
			if (convoy == null || convoy.Tile != destinationTile) return false;
			return CanHelp(pods, convoy);
		}

		public override void Arrived(List<ActiveTransporterInfo> transporters, PlanetTile tile)
		{
			Pawn helper = FirstPawn(transporters);
			base.Arrived(transporters, tile);
			ConvoyBattleUtility.Arrive(convoy, helper?.GetCaravan());
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_References.Look(ref convoy, "convoy");
		}

		private static Pawn FirstPawn(List<ActiveTransporterInfo> transporters)
		{
			for (int i = 0; i < transporters.Count; i++)
			{
				ThingOwner held = transporters[i].innerContainer;
				for (int j = 0; j < held.Count; j++)
				{
					if (held[j] is Pawn p) return p;
				}
			}
			return null;
		}

		private static FloatMenuAcceptanceReport CanHelp(IEnumerable<IThingHolder> pods, TradeConvoy convoy)
		{
			if (!CanFormCaravanAt(pods, convoy.Tile) || !TransportersArrivalActionUtility.AnyNonDownedColonist(pods)) return false;
			return ConvoyBattleUtility.CanHelp(convoy);
		}

		public static IEnumerable<FloatMenuOption> GetFloatMenuOptions(Action<PlanetTile, TransportersArrivalAction> launchAction, IEnumerable<IThingHolder> pods, TradeConvoy convoy, bool shuttle)
		{
			return TransportersArrivalActionUtility.GetFloatMenuOptions(() => CanHelp(pods, convoy),
				() => new TransportersArrivalAction_HelpConvoy(convoy, shuttle), "RimMarket.HelpConvoy".Translate(), launchAction, convoy.Tile);
		}
	}
}
