using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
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
    public static bool active;      // true while re-running after you choose
    public static bool queue;       // your choice
    public static bool inChosen;    // true while a right-click menu option runs
    public static bool intercepted; // popup already shown for this click
    public static FloatMenuOption option;
    public static bool colonistOrdering;
}

// Remember which right-click menu option is being run
[HarmonyPatch(typeof(FloatMenuOption), nameof(FloatMenuOption.Chosen))]
public static class Chosen_Patch
{
    static void Prefix(FloatMenuOption __instance, bool colonistOrdering)
    {
        if (QueueState.active) return;
        QueueState.inChosen = true;
        QueueState.intercepted = false;
        QueueState.option = __instance;
        QueueState.colonistOrdering = colonistOrdering;
    }

    static void Postfix()
    {
        if (QueueState.active) return;
        QueueState.inChosen = false;
        QueueState.option = null;
    }
}

// When that option gives a pawn an order, ask first, then re-run it with your choice
[HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJob))]
public static class TakeOrderedJob_Patch
{
    static bool Prefix(ref bool requestQueueing)
    {
        if (QueueState.active)
        {
            requestQueueing = QueueState.queue;
            return true;
        }

        if (!QueueState.inChosen || QueueState.option == null) return true;
        if (QueueState.intercepted) return false; // other selected pawns wait for the same choice

        QueueState.intercepted = true;
        FloatMenuOption opt = QueueState.option;
        bool co = QueueState.colonistOrdering;

        var options = new List<FloatMenuOption>
        {
            new FloatMenuOption("Do now", () => Run(opt, co, false)),
            new FloatMenuOption("Add to queue", () => Run(opt, co, true))
        };
        Find.WindowStack.Add(new FloatMenu(options));
        return false;
    }

    static void Run(FloatMenuOption opt, bool co, bool queue)
    {
        QueueState.active = true;
        QueueState.queue = queue;
        try { opt.Chosen(co, null); }
        finally { QueueState.active = false; }
    }
}
