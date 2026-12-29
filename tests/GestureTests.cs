using System;
using TapToAdd;

public static class GestureTests
{
    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }

    public static void Run()
    {
        foreach (bool triggerGrab in new[] { true, false })
        {
            foreach (bool both in new[] { true, false })
            {
                var state = new TapGesture();
                state.Begin(triggerGrab, triggerGrab || both, !triggerGrab || both);
                bool Step(bool hold, bool add) => triggerGrab ? state.Poll(hold, add) : state.Poll(add, hold);

                Check(!Step(true, both), "The initial grab must not add anything");
                Check(!Step(true, false), "Release must not add");
                Check(Step(true, true), "First press");
                for (int i = 0; i < 90; i++) Check(!Step(true, true), "Held repeat");
                Check(!Step(true, false), "Re-arm");
                Check(Step(true, true), "Press away from pocket is consumed");
                Check(!Step(true, true), "Move onto pocket while pressed");
                Check(!Step(true, false) && Step(true, true), "Fresh tap at another pocket");
                Check(!Step(false, true), "Release hold button");
                Check(!Step(true, false) && !Step(true, true), "No handoff until next grab");
            }
        }

        var left = new TapGesture();
        var right = new TapGesture();
        left.Begin(true, true, false);
        right.Begin(false, false, true);
        Check(left.Poll(true, true) && right.Poll(true, true), "Independent hands");
        Check(!left.Poll(false, false) && !right.Poll(false, true) && right.Poll(true, true), "Independent release");
        Console.WriteLine("Gesture tests passed");
    }
}
