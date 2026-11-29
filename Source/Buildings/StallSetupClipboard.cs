using System.Collections.Generic;

namespace RimMarket.Buildings
{
	public static class StallSetupClipboard
	{
		private static readonly List<StallOrder> copied = new List<StallOrder>();

		public static bool HasCopied => copied.Count > 0;

		public static void Copy(Building_MarketStall stall)
		{
			if (stall == null) return;
			copied.Clear();
			IReadOnlyList<StallOrder> orders = stall.Orders;
			for (int i = 0; i < orders.Count; i++) copied.Add(orders[i].Copy());
		}

		public static void PasteInto(Building_MarketStall stall)
		{
			if (stall == null || !HasCopied) return;
			stall.PasteOrders(copied);
		}
	}
}
