using Verse;

namespace RimMarket.Auction
{
	public class ConsignedLot : IExposable
	{
		public const int Waiting = 0;
		public const int Sold = 1;
		public const int Unsold = 2;

		public Pawn pawn;
		public string name;
		public int open;
		public int advance;
		public int state;
		public int price;
		public int share;
		public string buyer;

		public int Paid => advance + share;

		public void ExposeData()
		{
			Scribe_References.Look(ref pawn, "pawn");
			Scribe_Values.Look(ref name, "name");
			Scribe_Values.Look(ref open, "open");
			Scribe_Values.Look(ref advance, "advance");
			Scribe_Values.Look(ref state, "state");
			Scribe_Values.Look(ref price, "price");
			Scribe_Values.Look(ref share, "share");
			Scribe_Values.Look(ref buyer, "buyer");
		}
	}
}
