using System;
using System.Runtime.CompilerServices;
using BepInEx;
using Footlong;
using HarmonyLib;
using UnityEngine;
using Hand = Footlong.InteractionHand;
using Grab = Footlong.InteractionHand.GrabInput;

namespace TapToAdd
{
    [BepInPlugin(Id, "Tap to Add", BuildInfo.PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "io.github.sandrosmaximus.taptoadd";
        private static readonly ConditionalWeakTable<Hand, Session> Hands = new();
        private static Plugin instance;
        private Harmony harmony;
        private bool active;

        private void Awake()
        {
            instance = this;
            harmony = new Harmony(Id);
            try
            {
                PocketDraw.Prepare();
                harmony.Patch(AccessTools.DeclaredMethod(typeof(Hand), "Grab",
                    new[] { typeof(Interactable), typeof(Grab), typeof(Hand.InteractSource),
                            typeof(GrabPoint), typeof(bool) }),
                    postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterGrab)));
                harmony.Patch(AccessTools.DeclaredMethod(typeof(Hand), "Update", Type.EmptyTypes),
                    postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterUpdate)));
                active = true;
                Logger.LogInfo($"Tap to Add {BuildInfo.Version} ready.");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Tap to Add disabled during setup: {ex}");
                harmony.UnpatchSelf();
            }
        }

        private void OnDestroy()
        {
            active = false;
            harmony?.UnpatchSelf();
            instance = null;
        }

        private static void Disable(Exception ex)
        {
            instance.active = false;
            instance.Logger.LogError($"Tap to Add stopped for this run: {ex}");
        }

        // A pocket calls ForceGrab(Generic) inside the original player grab.
        // Capture the outer grab so converting a single into a stack keeps its button.
        private static void AfterGrab(Hand __instance, Grab __1, Hand.InteractSource __2)
        {
            if (!instance || !instance.active || __2 != Hand.InteractSource.Player ||
                (__1 != Grab.Grip && __1 != Grab.Trigger)) return;
            try
            {
                Hands.Remove(__instance);
                var held = __instance.HoldingInteractable;
                if (!held || !Ammo.Profile(held.throwable)) return;

                bool trigger = __instance.TriggerInputRaw;
                bool grip = __instance.GripInput;
                var session = new Session { Held = held };
                session.Gesture.Begin(__1 == Grab.Trigger, trigger, grip);
                Hands.Add(__instance, session);
            }
            catch (Exception ex) { Disable(ex); }
        }

        private static void AfterUpdate(Hand __instance, IStorage ___hoveringStorage,
                                        IStorage ___hoveringInvalidStorage, LayerMask ___storageHoverMask)
        {
            if (!instance || !instance.active || !Hands.TryGetValue(__instance, out var session)) return;
            try
            {
                if (!session.Held || session.Held != __instance.HoldingInteractable || Pause.IsPaused)
                {
                    Hands.Remove(__instance);
                    return;
                }

                if (!session.Gesture.Poll(__instance.TriggerInputRaw, __instance.GripInput)) return;
                if (Ammo.TryAdd(__instance, ___hoveringStorage as Pocket, ___hoveringInvalidStorage as Pocket,
                                ___storageHoverMask, session.HoverBuffer))
                {
                    session.Held = __instance.HoldingInteractable;
                    _ = __instance.PlayHapticTaps(0.35f, 1, 0.045f);
                }
            }
            catch (Exception ex) { Disable(ex); }
        }

        private sealed class Session
        {
            internal readonly Collider[] HoverBuffer = new Collider[32];
            internal Interactable Held;
            internal TapGesture Gesture;
        }
    }
}
