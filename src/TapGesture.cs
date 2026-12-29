namespace TapToAdd
{
    // One instance per hand. A missed press is consumed even outside a pocket.
    internal struct TapGesture
    {
        private bool active;
        private bool holdTrigger;
        private bool secondaryDown;

        internal void Begin(bool triggerGrab, bool trigger, bool grip)
        {
            holdTrigger = triggerGrab;
            active = holdTrigger ? trigger : grip;
            secondaryDown = holdTrigger ? grip : trigger;
        }

        internal bool Poll(bool trigger, bool grip)
        {
            if (!active || !(holdTrigger ? trigger : grip))
            {
                active = false;
                return false;
            }

            bool down = holdTrigger ? grip : trigger;
            bool pressed = down && !secondaryDown;
            secondaryDown = down;
            return pressed;
        }
    }
}
