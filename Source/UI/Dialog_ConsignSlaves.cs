using System.Collections.Generic;
using RimMarket.Auction;
using RimMarket.Inn;
using RimMarket.Market;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;
using Verse.Sound;

namespace RimMarket.UI
{
	public class Dialog_ConsignSlaves : Window
	{
		private const float RowHeight = 34f;
		private const float HeaderHeight = 26f;
		private const float SectionGap = 16f;
		private const float SectionHeight = 30f;
		private const float BottomHeight = 40f;
		private const int RefreshFrames = 60;
		private const float ColKind = 90f;
		private const float ColAge = 50f;
		private const float ColValue = 80f;
		private const float ColOpen = 90f;
		private const float ColNow = 90f;
		private const float ColPick = 80f;
		private const float ColOutcome = 310f;

		private static readonly Color Dim = new Color(0.65f, 0.65f, 0.65f);
		private static readonly Color Soft = new Color(0.8f, 0.8f, 0.8f);
		private static readonly Color Bad = new Color(1f, 0.45f, 0.4f);

		private class Row
		{
			public Pawn pawn;
			public int value;
			public int open;
			public int advance;
			public string blocked;
		}

		private readonly Building_AuctionBlock block;
		private readonly StallVisit visit;
		private readonly List<Row> rows = new List<Row>();
		private readonly HashSet<Pawn> picked = new HashSet<Pawn>();
		private Vector2 scroll;
		private int refreshFrame = -9999;
		private int purse;

		public override Vector2 InitialSize => new Vector2(820f, 640f);

		public Dialog_ConsignSlaves(Building_AuctionBlock block, StallVisit visit)
		{
			this.block = block;
			this.visit = visit;
			doCloseX = true;
			absorbInputAroundWindow = true;
			forcePause = true;
		}

		private bool Open => block != null && visit != null && AuctionUtility.ConsignVisit(block) == visit;

		private Row RowFor(Pawn p)
		{
			for (int i = 0; i < rows.Count; i++)
			{
				if (rows[i].pawn == p) return rows[i];
			}
			return null;
		}

		private void Refresh()
		{
			refreshFrame = Time.frameCount;
			rows.Clear();
			purse = InnUtility.SilverAmong(visit.lord.ownedPawns);
			List<Pawn> pawns = AuctionUtility.Consignable(visit);
			for (int i = 0; i < pawns.Count; i++)
			{
				Pawn p = pawns[i];
				int open = AuctionUtility.StartPrice(p);
				rows.Add(new Row
				{
					pawn = p,
					value = Mathf.RoundToInt(p.MarketValue),
					open = open,
					advance = AuctionUtility.Advance(open),
					blocked = AuctionUtility.SellerFor(p, visit) == null ? "RimMarket.ConsignNoSeller".Translate().ToString() : null,
				});
			}
			rows.SortByDescending(r => r.value);
			picked.RemoveWhere(p => RowFor(p)?.blocked != null || RowFor(p) == null);
		}

		private int PickedTotal()
		{
			int total = 0;
			for (int i = 0; i < rows.Count; i++)
			{
				if (picked.Contains(rows[i].pawn)) total += rows[i].advance;
			}
			return total;
		}

		private int PaidSoFar()
		{
			int total = 0;
			for (int i = 0; i < visit.consigned.Count; i++) total += visit.consigned[i].Paid;
			return total;
		}

		public override void DoWindowContents(Rect inRect)
		{
			if (!Open)
			{
				Close();
				return;
			}
			if (Time.frameCount - refreshFrame > RefreshFrames) Refresh();

			float y = inRect.y;
			Text.Font = GameFont.Medium;
			Widgets.Label(new Rect(inRect.x, y, inRect.width - 30f, 34f), "RimMarket.ConsignTitle".Translate(visit.faction?.Name ?? "?"));
			Text.Font = GameFont.Small;
			y += 38f;
			string intro = "RimMarket.ConsignIntro".Translate(AuctionUtility.FeePercent);
			float h = Text.CalcHeight(intro, inRect.width);
			GUI.color = Soft;
			Widgets.Label(new Rect(inRect.x, y, inRect.width, h), intro);
			GUI.color = Color.white;
			y += h + 8f;

			if (Widgets.ButtonText(new Rect(inRect.x, y, 120f, 26f), "RimMarket.ConsignPickAll".Translate()))
			{
				for (int i = 0; i < rows.Count; i++)
				{
					if (rows[i].blocked == null) picked.Add(rows[i].pawn);
				}
			}
			if (Widgets.ButtonText(new Rect(inRect.x + 128f, y, 120f, 26f), "RimMarket.ConsignPickNone".Translate())) picked.Clear();
			Text.Anchor = TextAnchor.MiddleRight;
			Widgets.Label(new Rect(inRect.x + 260f, y, inRect.width - 260f, 26f), "RimMarket.ConsignPurse".Translate(purse));
			Text.Anchor = TextAnchor.UpperLeft;
			y += 34f;

			float bottom = inRect.yMax - BottomHeight - 8f;
			var outRect = new Rect(inRect.x, y, inRect.width, bottom - y);
			var viewRect = new Rect(0f, 0f, outRect.width - 16f, Mathf.Max(ContentHeight(), outRect.height - 1f));
			Widgets.BeginScrollView(outRect, ref scroll, viewRect);
			DrawContent(viewRect.width);
			Widgets.EndScrollView();

			DrawBottom(new Rect(inRect.x, inRect.yMax - BottomHeight, inRect.width, BottomHeight));
		}

		private float ContentHeight()
		{
			float height = HeaderHeight + 2f + Mathf.Max(1, rows.Count) * RowHeight;
			if (visit.consigned.Count > 0)
				height += SectionGap + SectionHeight + HeaderHeight + 2f + visit.consigned.Count * RowHeight;
			return height;
		}

		private void DrawContent(float width)
		{
			float y = 0f;
			DrawHeader(new Rect(0f, y, width, HeaderHeight));
			y += HeaderHeight + 2f;
			if (rows.Count == 0)
			{
				GUI.color = Dim;
				Text.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(new Rect(6f, y, width - 6f, RowHeight), "RimMarket.ConsignNobody".Translate());
				Text.Anchor = TextAnchor.UpperLeft;
				GUI.color = Color.white;
				y += RowHeight;
			}
			for (int i = 0; i < rows.Count; i++)
			{
				DrawRow(new Rect(0f, y, width, RowHeight), rows[i], i);
				y += RowHeight;
			}
			if (visit.consigned.Count == 0) return;
			y += SectionGap;
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new Rect(0f, y, width, SectionHeight), "RimMarket.ConsignWithMerchant".Translate(PaidSoFar()));
			Text.Anchor = TextAnchor.UpperLeft;
			y += SectionHeight;
			DrawLotHeader(new Rect(0f, y, width, HeaderHeight));
			y += HeaderHeight + 2f;
			SlaveAuction auction = MarketManager.Instance?.AuctionOf(visit);
			for (int i = 0; i < visit.consigned.Count; i++)
			{
				DrawLot(new Rect(0f, y, width, RowHeight), visit.consigned[i], auction, i);
				y += RowHeight;
			}
		}

		private static void HeaderCell(ref float x, float y, float width, float height, string key)
		{
			Widgets.Label(new Rect(x, y, width, height), key.Translate());
			x += width;
		}

		private void DrawHeader(Rect rect)
		{
			GUI.color = new Color(0.75f, 0.75f, 0.75f);
			float colName = rect.width - ColKind - ColAge - ColValue - ColOpen - ColNow - ColPick;
			float x = rect.x;
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new Rect(x + 38f, rect.y, colName - 38f, rect.height), "RimMarket.ConsignColName".Translate());
			x += colName;
			Text.Anchor = TextAnchor.MiddleCenter;
			HeaderCell(ref x, rect.y, ColKind, rect.height, "RimMarket.ConsignColKind");
			HeaderCell(ref x, rect.y, ColAge, rect.height, "RimMarket.ConsignColAge");
			HeaderCell(ref x, rect.y, ColValue, rect.height, "RimMarket.ConsignColValue");
			HeaderCell(ref x, rect.y, ColOpen, rect.height, "RimMarket.ConsignColOpen");
			HeaderCell(ref x, rect.y, ColNow, rect.height, "RimMarket.ConsignColNow");
			HeaderCell(ref x, rect.y, ColPick, rect.height, "RimMarket.ConsignColPick");
			Text.Anchor = TextAnchor.UpperLeft;
			GUI.color = Color.white;
			Widgets.DrawLineHorizontal(rect.x, rect.yMax, rect.width);
		}

		private void DrawLotHeader(Rect rect)
		{
			GUI.color = new Color(0.75f, 0.75f, 0.75f);
			float colName = rect.width - ColOpen - ColNow - ColOutcome;
			float x = rect.x;
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new Rect(x + 38f, rect.y, colName - 38f, rect.height), "RimMarket.ConsignColName".Translate());
			x += colName;
			Text.Anchor = TextAnchor.MiddleCenter;
			HeaderCell(ref x, rect.y, ColOpen, rect.height, "RimMarket.ConsignColOpen");
			HeaderCell(ref x, rect.y, ColNow, rect.height, "RimMarket.ConsignColPaid");
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new Rect(x + 10f, rect.y, ColOutcome - 10f, rect.height), "RimMarket.ConsignColOutcome".Translate());
			Text.Anchor = TextAnchor.UpperLeft;
			GUI.color = Color.white;
			Widgets.DrawLineHorizontal(rect.x, rect.yMax, rect.width);
		}

		private static string KindLabel(Pawn p)
		{
			return (p.IsSlaveOfColony ? "Slave".Translate() : "Prisoner".Translate()).CapitalizeFirst();
		}

		private void DrawRow(Rect rect, Row row, int index)
		{
			if (index % 2 == 1) Widgets.DrawLightHighlight(rect);
			bool free = row.blocked == null;
			bool on = free && picked.Contains(row.pawn);
			if (free) Widgets.DrawHighlightIfMouseover(rect);
			float colName = rect.width - ColKind - ColAge - ColValue - ColOpen - ColNow - ColPick;
			float x = rect.x;
			Widgets.ThingIcon(new Rect(x + 4f, rect.y + 3f, 28f, 28f), row.pawn);
			GUI.color = Color.white;
			Widgets.InfoCardButton(x + colName - 28f, rect.y + 5f, row.pawn);
			if (!free) GUI.color = Dim;
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new Rect(x + 38f, rect.y, colName - 70f, rect.height), row.pawn.LabelShortCap.Truncate(colName - 70f));
			x += colName;
			Text.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(new Rect(x, rect.y, ColKind, rect.height), KindLabel(row.pawn));
			x += ColKind;
			Widgets.Label(new Rect(x, rect.y, ColAge, rect.height), row.pawn.ageTracker.AgeBiologicalYears.ToString());
			x += ColAge;
			Widgets.Label(new Rect(x, rect.y, ColValue, rect.height), row.value.ToString());
			x += ColValue;
			if (free)
			{
				Widgets.Label(new Rect(x, rect.y, ColOpen, rect.height), row.open.ToString());
				x += ColOpen;
				Widgets.Label(new Rect(x, rect.y, ColNow, rect.height), row.advance.ToString());
				x += ColNow;
				Widgets.CheckboxDraw(x + (ColPick - 24f) / 2f, rect.y + 5f, on, disabled: false);
			}
			else
			{
				Text.Font = GameFont.Tiny;
				Widgets.Label(new Rect(x, rect.y, ColOpen + ColNow + ColPick, rect.height), row.blocked);
				Text.Font = GameFont.Small;
			}
			GUI.color = Color.white;
			Text.Anchor = TextAnchor.UpperLeft;
			if (!free || !Widgets.ButtonInvisible(rect)) return;
			if (on)
			{
				picked.Remove(row.pawn);
				SoundDefOf.Checkbox_TurnedOff.PlayOneShotOnCamera();
			}
			else
			{
				picked.Add(row.pawn);
				SoundDefOf.Checkbox_TurnedOn.PlayOneShotOnCamera();
			}
		}

		private string Outcome(ConsignedLot lot, SlaveAuction auction)
		{
			if (lot.state == ConsignedLot.Sold) return "RimMarket.ConsignStateSold".Translate(lot.buyer ?? "?", lot.price);
			if (lot.state == ConsignedLot.Unsold) return "RimMarket.ConsignStateUnsold".Translate();
			if (lot.pawn == null || lot.pawn.Dead || lot.pawn.GetLord() != visit.lord) return "RimMarket.ConsignStateGone".Translate();
			if (auction != null && auction.LotRunning && auction.lot == lot.pawn) return "RimMarket.ConsignStateBlock".Translate(auction.price);
			return "RimMarket.ConsignStateWaiting".Translate();
		}

		private void DrawLot(Rect rect, ConsignedLot lot, SlaveAuction auction, int index)
		{
			if (index % 2 == 1) Widgets.DrawLightHighlight(rect);
			float colName = rect.width - ColOpen - ColNow - ColOutcome;
			float x = rect.x;
			if (lot.pawn != null && lot.pawn.Spawned) Widgets.ThingIcon(new Rect(x + 4f, rect.y + 3f, 28f, 28f), lot.pawn);
			GUI.color = lot.state == ConsignedLot.Waiting ? Color.white : Soft;
			Text.Anchor = TextAnchor.MiddleLeft;
			string name = lot.name ?? "?";
			Widgets.Label(new Rect(x + 38f, rect.y, colName - 42f, rect.height), name.Truncate(colName - 42f));
			x += colName;
			Text.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(new Rect(x, rect.y, ColOpen, rect.height), lot.open.ToString());
			x += ColOpen;
			Widgets.Label(new Rect(x, rect.y, ColNow, rect.height), lot.Paid.ToString());
			x += ColNow;
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new Rect(x + 10f, rect.y, ColOutcome - 10f, rect.height), Outcome(lot, auction));
			Text.Anchor = TextAnchor.UpperLeft;
			GUI.color = Color.white;
		}

		private void DrawBottom(Rect rect)
		{
			if (Widgets.ButtonText(new Rect(rect.x, rect.y, 120f, rect.height), "CloseButton".Translate())) Close();
			int count = picked.Count;
			int total = PickedTotal();
			bool shortOfSilver = total > purse;
			bool ready = count > 0 && !shortOfSilver;
			var button = new Rect(rect.xMax - 200f, rect.y, 200f, rect.height);
			if (count > 0)
			{
				GUI.color = shortOfSilver ? Bad : Color.white;
				Text.Anchor = TextAnchor.MiddleRight;
				string summary = shortOfSilver
					? "RimMarket.ConsignSummaryShort".Translate(count, total, purse)
					: "RimMarket.ConsignSummary".Translate(count, total);
				Widgets.Label(new Rect(rect.x + 130f, rect.y, button.x - rect.x - 140f, rect.height), summary);
				Text.Anchor = TextAnchor.UpperLeft;
			}
			GUI.color = ready ? Color.white : Dim;
			bool clicked = Widgets.ButtonText(button, "RimMarket.ConsignButton".Translate(count), active: ready);
			GUI.color = Color.white;
			if (clicked && ready) AskToConsign(total);
		}

		private void AskToConsign(int total)
		{
			var chosen = new List<Pawn>();
			var lines = new List<string>();
			for (int i = 0; i < rows.Count; i++)
			{
				Row r = rows[i];
				if (!picked.Contains(r.pawn)) continue;
				chosen.Add(r.pawn);
				lines.Add("  - " + "RimMarket.ConsignOption".Translate(r.pawn.LabelShortCap, r.advance, r.open));
			}
			if (chosen.Count == 0) return;
			string ask = "RimMarket.ConsignConfirm".Translate(visit.faction?.Name ?? "?", string.Join("\n", lines), total, AuctionUtility.FeePercent);
			Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(ask, () =>
			{
				MarketManager.Instance?.ConsignAll(chosen, visit, block);
				picked.Clear();
				refreshFrame = -9999;
			}, destructive: true));
		}
	}
}
