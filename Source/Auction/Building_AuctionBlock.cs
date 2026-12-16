using System.Collections.Generic;
using RimMarket.Market;
using RimMarket.UI;
using RimWorld;
using Verse;

namespace RimMarket.Auction
{
	public class Building_AuctionBlock : Building
	{
		private SlaveAuction Auction => MarketManager.Instance?.AuctionAt(this);

		public override void Print(SectionLayer layer)
		{
			if (AuctionCage.ChosenFor(this)) AuctionCage.Print(layer, this);
			else base.Print(layer);
		}

		public override string GetInspectString()
		{
			string s = base.GetInspectString();
			var lines = new List<string>();
			if (!s.NullOrEmpty()) lines.Add(s);
			SlaveAuction a = Auction;
			if (a == null)
			{
				lines.Add("RimMarket.AuctionIdle".Translate());
				if (Spawned && MarketUtility.MarkerAt(Map, Position) == null) lines.Add("RimMarket.StallNoMarker".Translate());
			}
			else if (a.paused)
			{
				lines.Add("RimMarket.AuctionPausedLine".Translate(RimMarketMod.Settings.auctionStartHour));
			}
			else if (!a.LotRunning)
			{
				int wait = a.nextLotTick - Find.TickManager.TicksGame;
				lines.Add("RimMarket.AuctionNextLot".Translate((wait > 0 ? wait : 0).ToStringTicksToPeriod()));
			}
			else
			{
				lines.Add("RimMarket.AuctionLotLine".Translate(a.lotNumber, a.lot.LabelShortCap, UnityEngine.Mathf.RoundToInt(a.lot.MarketValue)));
				lines.Add("RimMarket.AuctionBidLine".Translate(a.price, LeaderLabel(a),
					(a.lotEndTick - Find.TickManager.TicksGame).ToStringTicksToPeriod()));
				int open = MarketManager.Instance?.VisitById(a.visitId)?.OpenPriceOf(a.lot) ?? -1;
				if (open > 0) lines.Add("RimMarket.ConsignLotLine".Translate(AuctionUtility.Share(open, a.price)));
				else lines.Add("RimMarket.AuctionColonySilver".Translate(AuctionUtility.ColonySilver(Map)));
			}
			return string.Join("\n", lines);
		}

		public static string LeaderLabel(SlaveAuction a)
		{
			switch (a.leader)
			{
				case SlaveAuction.LeaderPlayer: return "RimMarket.AuctionLeaderYou".Translate();
				case SlaveAuction.LeaderBidder: return a.Leader?.name ?? "?";
				default: return "RimMarket.AuctionLeaderNone".Translate();
			}
		}

		public override IEnumerable<Gizmo> GetGizmos()
		{
			foreach (Gizmo g in base.GetGizmos()) yield return g;
			if (Faction == Faction.OfPlayer && RimMarketMod.Settings.slaveAuctions)
			{
				var consign = new Command_Action
				{
					defaultLabel = "RimMarket.ConsignLabel".Translate(),
					defaultDesc = "RimMarket.ConsignDesc".Translate(AuctionUtility.FeePercent),
					icon = RimMarketIcons.Consign,
					action = OpenConsignWindow,
				};
				if (AuctionUtility.ConsignVisit(this, out bool onTheWay) == null)
					consign.Disable((onTheWay ? "RimMarket.ConsignMerchantComing" : "RimMarket.ConsignNoMerchant").Translate());
				yield return consign;
			}
			SlaveAuction a = Auction;
			if (a == null || !a.LotRunning) yield break;
			int next = AuctionUtility.NextBid(a);
			var bid = new Command_Action
			{
				defaultLabel = "RimMarket.AuctionBidLabel".Translate(next),
				defaultDesc = "RimMarket.AuctionBidDesc".Translate(a.lot.LabelShortCap, next),
				icon = RimMarketIcons.Bid,
				action = () => MarketManager.Instance?.PlayerBid(a),
			};
			if (MarketManager.Instance != null && MarketManager.Instance.OwnLot(a)) bid.Disable("RimMarket.AuctionOwnLot".Translate());
			else if (a.leader == SlaveAuction.LeaderPlayer) bid.Disable("RimMarket.AuctionYouLead".Translate());
			else if (AuctionUtility.ColonySilver(Map) < next) bid.Disable("RimMarket.AuctionNotEnoughSilver".Translate(next));
			yield return bid;
		}

		private void OpenConsignWindow()
		{
			StallVisit v = AuctionUtility.ConsignVisit(this);
			if (v != null) Find.WindowStack.Add(new Dialog_ConsignSlaves(this, v));
		}
	}
}
