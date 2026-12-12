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
    public static bool active;
    public static bool queue;
}

[HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJobPrioritizedWork))]
public static class PrioritizedWork_Patch
{
    static bool Prefix(Pawn_JobTracker __instance, Job job, WorkGiver giver, IntVec3 cell)
    {
        if (QueueState.active) return true;

        var options = new List<FloatMenuOption>
        {
            new FloatMenuOption("Do now", () => Run(__instance, job, giver, cell, false)),
            new FloatMenuOption("Add to queue", () => Run(__instance, job, giver, cell, true))
        };
        Find.WindowStack.Add(new FloatMenu(options));
        return false;
    }

    static void Run(Pawn_JobTracker jobs, Job job, WorkGiver giver, IntVec3 cell, bool queue)
    {
        QueueState.active = true;
        QueueState.queue = queue;
        try { jobs.TryTakeOrderedJobPrioritizedWork(job, giver, cell); }
        finally { QueueState.active = false; }
    }
}

[HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJob))]
public static class TakeOrderedJob_Patch
{
    static void Prefix(ref bool requestQueueing)
    {
        if (QueueState.active) requestQueueing = QueueState.queue;
    }
}
