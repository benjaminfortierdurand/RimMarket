using System;
using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimMarket.Compat
{
	public static class RimTollBridge
	{
		private static bool resolved;
		private static PropertyInfo instanceProp;
		private static MethodInfo resentmentFor;
		private static MethodInfo memoryFor;
		private static FieldInfo lastTollTick;
		private static FieldInfo suppressPatch;
		private static Type tollVisit;
		private static FieldInfo caseIdField;
		private static MethodInfo getCase;
		private static FieldInfo originalJobField;

		public static bool Available
		{
			get
			{
				Resolve();
				return instanceProp != null && resentmentFor != null && memoryFor != null && lastTollTick != null;
			}
		}

		private static void Resolve()
		{
			if (resolved) return;
			resolved = true;
			try
			{
				Type state = GenTypes.GetTypeInAnyAssembly("RimToll.GameComponent_TollState");
				Type memory = GenTypes.GetTypeInAnyAssembly("RimToll.FactionTollMemory");
				if (state == null || memory == null) return;
				instanceProp = state.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
				resentmentFor = state.GetMethod("ResentmentFor", BindingFlags.Public | BindingFlags.Instance,
					null, new[] { typeof(Faction) }, null);
				memoryFor = state.GetMethod("MemoryFor", BindingFlags.Public | BindingFlags.Instance,
					null, new[] { typeof(Faction), typeof(bool) }, null);
				lastTollTick = memory.GetField("lastTollTick", BindingFlags.Public | BindingFlags.Instance);
				suppressPatch = state.GetField("SuppressPatch", BindingFlags.Public | BindingFlags.Static);
				if (suppressPatch != null && suppressPatch.FieldType != typeof(bool)) suppressPatch = null;
				tollVisit = GenTypes.GetTypeInAnyAssembly("RimToll.AI.LordJob_TollVisit");
				caseIdField = tollVisit?.GetField("caseId", BindingFlags.Public | BindingFlags.Instance);
				getCase = state.GetMethod("GetCase", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int) }, null);
				originalJobField = GenTypes.GetTypeInAnyAssembly("RimToll.TollCase")?.GetField("originalJob", BindingFlags.Public | BindingFlags.Instance);
				if (caseIdField != null && caseIdField.FieldType != typeof(int)) caseIdField = null;
			}
			catch (Exception e)
			{
				Log.Warning("[RimMarket] RimToll bridge unavailable: " + e.Message);
				instanceProp = null;
				resentmentFor = null;
				memoryFor = null;
				lastTollTick = null;
				caseIdField = null;
			}
		}

		public static bool WithoutBooth(Func<bool> arrive)
		{
			Resolve();
			if (suppressPatch == null) return arrive();
			bool before;
			try
			{
				before = (bool)suppressPatch.GetValue(null);
				suppressPatch.SetValue(null, true);
			}
			catch (Exception e)
			{
				Log.Warning("[RimMarket] RimToll booth pass failed: " + e.Message);
				suppressPatch = null;
				return arrive();
			}
			try
			{
				return arrive();
			}
			finally
			{
				try { suppressPatch?.SetValue(null, before); }
				catch { }
			}
		}

		private static object Instance()
		{
			try { return instanceProp?.GetValue(null, null); }
			catch { return null; }
		}

		public static float Resentment(Faction faction)
		{
			if (faction == null || !Available) return 0f;
			try
			{
				object inst = Instance();
				if (inst == null) return 0f;
				return (float)resentmentFor.Invoke(inst, new object[] { faction });
			}
			catch (Exception e)
			{
				Log.Warning("[RimMarket] RimToll resentment read failed: " + e.Message);
				return 0f;
			}
		}

		public static LordJob OriginalJob(Lord lord)
		{
			LordJob job = lord?.LordJob;
			if (job == null) return null;
			Resolve();
			if (tollVisit == null || caseIdField == null || getCase == null || originalJobField == null || !tollVisit.IsInstanceOfType(job)) return null;
			try
			{
				object inst = Instance();
				if (inst == null) return null;
				object tollCase = getCase.Invoke(inst, new object[] { (int)caseIdField.GetValue(job) });
				return tollCase == null ? null : originalJobField.GetValue(tollCase) as LordJob;
			}
			catch (Exception e)
			{
				Log.Warning("[RimMarket] RimToll toll case read failed: " + e.Message);
				caseIdField = null;
				return null;
			}
		}

		public static int LastTollTick(Faction faction)
		{
			if (faction == null || !Available) return -1;
			try
			{
				object inst = Instance();
				if (inst == null) return -1;
				object memory = memoryFor.Invoke(inst, new object[] { faction, false });
				if (memory == null) return -1;
				return (int)lastTollTick.GetValue(memory);
			}
			catch (Exception e)
			{
				Log.Warning("[RimMarket] RimToll memory read failed: " + e.Message);
				return -1;
			}
		}
	}
}
