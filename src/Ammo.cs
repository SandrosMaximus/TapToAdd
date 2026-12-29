using System;
using System.Collections.Generic;
using Footlong;
using UnityEngine;

namespace TapToAdd
{
    internal static class Ammo
    {
        internal static MultiGrabProfile Profile(Throwable item)
        {
            var first = FirstRound(item);
            if (!ReadRound(first, out _)) return null;
            return item.IsMultiGrab ? item.selfMultiGrab.profile : item.multiGrabProfile;
        }

        private static Throwable FirstRound(Throwable item)
        {
            if (!item || !item.IsMultiGrab) return item;
            var stack = item.selfMultiGrab;
            return stack && stack.children.Count >= 2 ? stack.children[0] : null;
        }

        private static bool ReadRound(Throwable item, out RoundData data)
        {
            data = null;
            if (!item || !item.TryGetComponent<Round>(out var round)) return false;
            data = round.roundData;
            return data != null && !data.fired;
        }

        private static Throwable StoredItem(Pocket pocket)
        {
            var stored = pocket.GetMainStored();
            if (!stored || stored.IsBeingDestroyed) return null;
            var root = stored.TryGetComponent<VirtualRigidbody>(out var body) && body.parent
                ? body.parent.interactable
                : stored.interactable;
            return root ? root.throwable : null;
        }

        internal static bool TryAdd(InteractionHand hand, Pocket dropTarget, Pocket blockedDropTarget,
                                    LayerMask storageMask, Collider[] buffer)
        {
            var held = hand.HoldingInteractable.throwable;
            var profile = Profile(held);
            if (!profile) return false;

            var stack = held.IsMultiGrab ? held.selfMultiGrab : null;
            int count = stack ? stack.children.Count : 1;
            if (count >= profile.maxItemCount) return false;

            var point = hand.HoverPosition;
            var pickup = HoveredPickup(dropTarget, point, profile)
                ?? HoveredPickup(blockedDropTarget, point, profile)
                ?? ScanPockets(hand, storageMask, buffer, profile);
            if (!pickup.HasValue) return false;

            // Let the game split or collapse the pocket stack before adding its first child.
            var draw = pickup.Value;
            if (draw.Round == held) return false;
            PocketDraw.TakeOne(draw.Source, hand, out var item, draw.Pocket.transform);
            if (!item) return false;
            var added = item.interactable ? item.interactable.throwable : null;
            bool original = added == draw.Round;
            if ((!original && !IsSpawnLockedCopy(draw, added, profile)) ||
                !hand.HoldingInteractable || hand.HoldingInteractable.throwable != held)
            {
                if (original) ReturnLooseRound(draw.Source, item, added);
                throw new InvalidOperationException("The pocket or hand changed during pickup.");
            }

            // This follows MultiGrabInstance.TransferHands' occupied-hand path.
            if (stack)
                stack.AddChild(added, true);
            else
                stack = MultiGrabInstance.Create(profile, new List<Throwable> { held, added }, hand, true);

            if (!stack || stack.children.Count != count + 1 || !stack.children.Contains(added))
            {
                if (original) ReturnLooseRound(draw.Source, item, added);
                throw new InvalidOperationException("The game did not accept the cartridge.");
            }

            return true;
        }

        private static Pickup? HoveredPickup(Pocket pocket, Vector3 point, MultiGrabProfile profile)
        {
            return pocket && pocket.isActiveAndEnabled && pocket.IsNear(point, out _)
                ? GetPickup(pocket, profile)
                : null;
        }

        // If the game cannot select a drop target, scan the normal grab range
        // for the nearest pocket that can actually supply a compatible round.
        private static Pickup? ScanPockets(InteractionHand hand, LayerMask storageMask, Collider[] buffer,
                                           MultiGrabProfile profile)
        {
            var point = hand.HoverPosition;
            int mask = hand.HoverMask.value | storageMask.value;
            int count = Physics.OverlapSphereNonAlloc(point, hand.HoverRadius, buffer, mask,
                QueryTriggerInteraction.Collide);
            Pickup? nearest = null;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var collider = buffer[i];
                var body = collider.attachedRigidbody;
                if (!body || !body.TryGetComponent<Pocket>(out var pocket) || !pocket.isActiveAndEnabled)
                    continue;

                float distance = (collider.bounds.center - point).sqrMagnitude;
                if (distance >= bestDistance) continue;

                var pickup = GetPickup(pocket, profile);
                if (pickup.HasValue)
                {
                    nearest = pickup;
                    bestDistance = distance;
                }

            }

            Array.Clear(buffer, 0, count);
            return nearest;
        }

        private static Pickup? GetPickup(Pocket pocket, MultiGrabProfile profile)
        {
            var source = pocket.virtualPocket ? pocket.virtualPocketSource : pocket;
            // Virtual pockets forward to the real pocket even while its object is hidden.
            if (!source || !source.enabled || source.virtualPocket) return null;
            if (!source.Occupied) return null;
            if (source.Harnessed || source.IsHarnessing) return null;

            var stored = FirstRound(StoredItem(source));
            var incoming = Profile(stored);
            if (!incoming) return null;
            if (incoming.idHash != profile.idHash) return null;
            return new Pickup(pocket, source, stored);
        }

        // A spawn-locked draw returns a fresh object and retains the template.
        // Validate that shape before adding it. The game decides when to copy.
        private static bool IsSpawnLockedCopy(Pickup draw, Throwable copy, MultiGrabProfile profile)
        {
            if (!copy || copy.IsMultiGrab || copy.IsMultiGrabChild ||
                !copy.multiGrabProfile || copy.multiGrabProfile.idHash != profile.idHash ||
                FirstRound(StoredItem(draw.Source)) != draw.Round)
                return false;

            return ReadRound(copy, out var actual) && ReadRound(draw.Round, out var template)
                && actual.def == template.def;
        }

        private readonly struct Pickup
        {
            internal readonly Pocket Pocket;
            internal readonly Pocket Source;
            internal readonly Throwable Round;

            internal Pickup(Pocket pocket, Pocket source, Throwable round)
            {
                Pocket = pocket;
                Source = source;
                Round = round;
            }
        }

        private static void ReturnLooseRound(Pocket source, Storable item, Throwable round)
        {
            if (source && item && round && !item.IsInStorage && !round.IsMultiGrabChild &&
                round.interactable && !round.interactable.MainHoldingHand && source.CanStore(item, false))
                source.Store(item, false, false, false);
        }
    }
}
