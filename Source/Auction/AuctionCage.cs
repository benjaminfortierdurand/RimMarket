using RimWorld;
using UnityEngine;
using Verse;

namespace RimMarket.Auction
{
	[StaticConstructorOnStartup]
	public static class AuctionCage
	{
		public const string BasePath = "Things/Building/RimMarket_AuctionCage";
		private const string TopPath = "Things/Building/RimMarket_AuctionCageTop";
		private const float DrawSize = 2.7f;
		private const float OffsetZ = 0f;
		private const int TopRenderQueue = 2950;

		private static readonly Material BaseMat;
		private static readonly Material TopMat;

		static AuctionCage()
		{
			Texture2D baseTex = ContentFinder<Texture2D>.Get(BasePath, false);
			Texture2D topTex = ContentFinder<Texture2D>.Get(TopPath, false);
			if (baseTex != null) BaseMat = MaterialPool.MatFrom(baseTex, ShaderDatabase.Cutout, Color.white);
			if (topTex != null)
			{
				var req = new MaterialRequest(topTex, ShaderDatabase.Transparent, Color.white)
				{
					renderQueue = TopRenderQueue,
				};
				TopMat = MaterialPool.MatFrom(req);
			}
		}

		public static bool ChosenFor(Thing post)
		{
			return BaseMat != null && TopMat != null && post?.Graphic?.path == BasePath;
		}

		public static void Print(SectionLayer layer, Thing post)
		{
			var size = new Vector2(DrawSize, DrawSize);
			Vector3 center = post.TrueCenter();
			center.z += OffsetZ;
			center.y = AltitudeLayer.Floor.AltitudeFor();
			Printer_Plane.PrintPlane(layer, center, size, BaseMat);
			center.y = AltitudeLayer.PawnUnused.AltitudeFor();
			Printer_Plane.PrintPlane(layer, center, size, TopMat);
		}
	}
}
