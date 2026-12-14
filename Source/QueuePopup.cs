using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

[StaticConstructorOnStartup]
public static class QueuePopupInit
{
    static QueuePopupInit()
    {
        new Harmony("me.queuepopup").PatchAll();
    }
}

public static class QueueState
{
    public static bool queueMode;
    public const string Marker = " (+)";   // change this to (*) or anything you like
}

// Add a queue twin next to every right-click option
[HarmonyPatch(typeof(FloatMenuMakerMap), nameof(FloatMenuMakerMap.ChoicesAtFor))]
public static class Choices_Patch
{
    static void Postfix(ref List<FloatMenuOption> __result)
    {
        if (__result == null) return;

        var withTwins = new List<FloatMenuOption>();
        foreach (FloatMenuOption opt in __result)
        {
            withTwins.Add(opt);
            if (opt.Disabled) continue;

            FloatMenuOption original = opt;
            withTwins.Add(new FloatMenuOption(
                original.Label + QueueState.Marker,
                () =>
                {
                    QueueState.queueMode = true;
                    try { original.Chosen(true, null); }
                    finally { QueueState.queueMode = false; }
                },
                original.Priority));
        }
        __result = withTwins;
    }
}

// While a queue twin runs, make the order a queued one (what Shift does on PC)
[HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJob))]
public static class TakeOrderedJob_Patch
{
    static void Prefix(ref bool requestQueueing)
    {
        if (QueueState.queueMode) requestQueueing = true;
    }
}
