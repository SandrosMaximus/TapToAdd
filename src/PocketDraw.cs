using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Footlong;
using HarmonyLib;
using UnityEngine;
using Hand = Footlong.InteractionHand;

namespace TapToAdd
{
    // Only the private copy changes. The stock grab retains its own input,
    // handoff and haptics, and the game still decides when to spawn a copy.
    internal static class PocketDraw
    {
        private static bool verified;

        internal static void Prepare()
        {
            verified = false;
            var original = AccessTools.DeclaredMethod(typeof(Pocket), "RemoveFromPocket",
                new[] { typeof(Hand), typeof(Storable).MakeByRefType(), typeof(Transform) });
            if (original == null || original.ReturnType != typeof(void))
                throw new MissingMethodException("Pocket.RemoveFromPocket");

            var standin = AccessTools.DeclaredMethod(typeof(PocketDraw), nameof(TakeOne));
            var rewrite = AccessTools.DeclaredMethod(typeof(PocketDraw), nameof(Rewrite));
            Harmony.ReversePatch(original, new HarmonyMethod(standin), rewrite, null);
            if (!verified)
                throw new InvalidOperationException("The private pocket draw was not prepared.");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void TakeOne(Pocket pocket, Hand hand, out Storable item, Transform origin)
        {
            throw new InvalidOperationException("Pocket draw is unavailable.");
        }

        private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            var grab = AccessTools.Method(typeof(Hand), nameof(Hand.ForceGrab),
                new[] { typeof(Interactable), typeof(GrabPoint), typeof(Hand.GrabInput) });
            var taps = AccessTools.Method(typeof(Hand), nameof(Hand.PlayHapticTaps),
                new[] { typeof(float), typeof(int), typeof(float) });
            var input = AccessTools.Field(typeof(Hand.GrabInfo), nameof(Hand.GrabInfo.input));
            var read = code.Single(i => i.LoadsField(input));
            int index = code.IndexOf(read);
            if (read.opcode != OpCodes.Ldfld || index + 2 >= code.Count ||
                !code[index + 1].LoadsConstant((long)Hand.GrabInput.Trigger) ||
                code[index + 2].opcode != OpCodes.Ceq ||
                !code.Any(i => i.Calls(AccessTools.Method(typeof(MultiGrabInstance), nameof(MultiGrabInstance.RemoveChild)))))
                throw new InvalidOperationException("Unrecognized pocket split logic.");

            // Substitute same-signature static calls so labels and the evaluation stack stay intact.
            ReplaceWithCall(read, nameof(SingleRoundInput));
            ReplaceWithCall(code.Single(i => i.Calls(grab)), nameof(SkipGrab));
            ReplaceWithCall(code.Single(i => i.Calls(taps)), nameof(SkipTaps));
            verified = true;
            return code;
        }

        private static void ReplaceWithCall(CodeInstruction instruction, string target)
        {
            instruction.opcode = OpCodes.Call;
            instruction.operand = AccessTools.DeclaredMethod(typeof(PocketDraw), target);
        }

        private static Hand.GrabInput SingleRoundInput(ref Hand.GrabInfo _) => Hand.GrabInput.Trigger;

        private static void SkipGrab(Hand hand, Interactable item, GrabPoint point, Hand.GrabInput input) { }

        private static Awaitable SkipTaps(Hand hand, float amplitude, int count, float wavelength) => null;
    }
}
