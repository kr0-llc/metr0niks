using Hardlight.Sim;

namespace Hardlight.Runtime
{
    // Whose screen an event belongs on (kr0, 2026-11-07: "in 2p mode I see my teammate's heavy weapon info like 'perfect' or 'good'").
    // Pure: views ask it before they stamp, toast, flash, punch or hum. A partner's event keeps only its world-positioned burst and
    // its world-falloff sound; the HUD and the screen-space feel ignore it. Never read by the sim.
    public static class PilotScope
    {
        // The mech an event is about, or -1 when it is not a pilot's own event. Checked against HlEvents.cs: these are the events
        // whose A is a mech index. Events where a mech is only the B side (EnemyHit's shooter, Knock, Pinged, the tick's victim) are
        // world events and stay -1 here; MechOfB reads those.
        public static int MechOf(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.Shot:
                case HlEv.MechHit:
                case HlEv.MechDead:
                case HlEv.Relinked:   // GDD-D240
                case HlEv.Heavy:
                case HlEv.RingStart:
                case HlEv.HeavyDenied:
                case HlEv.Combo:
                case HlEv.Overheat:
                case HlEv.Cooled:
                case HlEv.Dash:
                case HlEv.Jet:
                case HlEv.LedgeVault:
                case HlEv.Landed:
                case HlEv.ScrapCollected:
                case HlEv.Repaired:
                case HlEv.Overclock:
                case HlEv.OverclockEnd:
                case HlEv.BusterBlast:
                case HlEv.PowerCast:
                case HlEv.PowerDenied:
                case HlEv.BlackoutStart:
                case HlEv.MortarLaunch:
                case HlEv.MortarImpact:
                case HlEv.AbilityDenied:
                case HlEv.AbilityReady:
                case HlEv.VentDump:
                case HlEv.WinchHook:
                case HlEv.WinchReel:       // GDD-D168: the reel pulse and the cable letting go are the winch pilot's own
                case HlEv.WinchRelease:
                case HlEv.NaniteRepair:
                case HlEv.CratePicked:
                case HlEv.CrateOpened:
                case HlEv.PingStart:
                case HlEv.DecoyStart:
                case HlEv.BeamOn:
                case HlEv.BeamOff:
                case HlEv.BeamReady:
                case HlEv.DashDenied:
                case HlEv.JetDenied:
                case HlEv.NetsightOut:     // GDD-D267: my own meter ran dry
                    return e.A;
                default: return -1;
            }
        }

        // The mech on the B side, for the events that name one there (-1 none): EnemyHit (the shooter), Knock, Pinged (the caster),
        // the tick drone's latch, shake, beep and boom, and a Bulwark's shield block.
        public static int MechOfB(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.EnemyHit:
                case HlEv.Knock:
                case HlEv.Pinged:
                case HlEv.TickShaken:
                    return Hardlight.Runtime.Feel.WinchCues.TickThrown(e.V) ? -1 : e.B;   // GDD-D170 (8): thrown by a partner's winch, not the rider's own shake-off: a world event
                case HlEv.TickLatched:
                case HlEv.TickBeep:
                case HlEv.TickBoom:
                case HlEv.ShieldBlock:
                    return e.B;
                default: return -1;
            }
        }

        /// True when the event is another pilot's own feedback: the HUD and the screen-space feel skip it on this machine.
        public static bool IsOther(in HlEvent e, int localIdx) { int m = MechOf(e); return m >= 0 && m != localIdx; }

        /// The same for the B side (a partner's hit marker, a tick riding a partner).
        public static bool IsOtherB(in HlEvent e, int localIdx) { int m = MechOfB(e); return m >= 0 && m != localIdx; }
    }
}
