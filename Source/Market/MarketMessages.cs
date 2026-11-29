using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimMarket.Market
{
	public static class MarketMessages
	{
		private const float LeftMargin = 160f;
		private const float CharWidth = 7.5f;
		private const char WideFrom = '⺀';
		private const char WideStop = '。';
		private const char WideBang = '！';
		private const char WideAsk = '？';

		public static void Show(string text, LookTargets targets, MessageTypeDef type)
		{
			if (text.NullOrEmpty()) return;
			if (Fits(text))
			{
				Messages.Message(text, targets, type, historical: true);
				return;
			}
			List<string> lines = Lines(text);
			for (int i = lines.Count - 1; i >= 0; i--)
				Messages.Message(lines[i], targets, i == 0 ? type : MessageTypeDefOf.SilentInput, historical: true);
		}

		private static bool Fits(string text)
		{
			float width = 0f;
			for (int i = 0; i < text.Length; i++) width += text[i] >= WideFrom ? CharWidth * 2f : CharWidth;
			return width <= Verse.UI.screenWidth - LeftMargin;
		}

		private static List<string> Lines(string text)
		{
			var lines = new List<string>();
			string line = "";
			foreach (string sentence in Sentences(text))
			{
				if (line.Length > 0 && !Fits(line + sentence))
				{
					lines.Add(line.TrimEnd());
					line = "";
				}
				line += sentence;
			}
			if (line.Length > 0) lines.Add(line.TrimEnd());
			return lines;
		}

		private static IEnumerable<string> Sentences(string text)
		{
			int start = 0;
			for (int i = 0; i < text.Length; i++)
			{
				char c = text[i];
				bool wide = c == WideStop || c == WideBang || c == WideAsk;
				bool plain = (c == '.' || c == '!' || c == '?') && i + 1 < text.Length && text[i + 1] == ' ';
				if (!wide && !plain) continue;
				int stop = wide ? i + 1 : i + 2;
				yield return text.Substring(start, stop - start);
				start = stop;
			}
			if (start < text.Length) yield return text.Substring(start);
		}
	}
}
