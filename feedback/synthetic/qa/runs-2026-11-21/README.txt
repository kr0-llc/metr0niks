Playtester 2026-11-21 (op 2 and the smarter mobs). Headless .NET 8 harness on the deterministic sim, no Unity; one JSON line per run.
Made by the probes in unity/Assets/Hardlight/Tests/QA/QaOpProbe.cs (pilot: QaOpPilot.cs): Waves (jump to wave N, armour 1e5, 90 s, seeds 4-9),
FullUplink (whole raid, real armour, 600 s cap), Op2Step (Foundry Convoy, Strike, Uplink at alert 2, seeds 4-7, 900 s cap), Captain (one Riot
Captain 40 m off, 150 s), Jugg (the Uplink Juggernaut from the activation, real armour, 240 s), Backoff (a still god-off mech vs a lone walker / the boss).
-nocamp: the camping state reset every tick (Mech.CampN/CampT = 0); -acekit: the camper given the optimizer garage at that level.
hits.by: armour lost by source, from HitAttrib (projectile or nearest enemy and its state); "boss-bolt" outside a boss fight is the Riot Captain's red riot gun.
mover.dodgeableShare: the QaMover's own count (damage it saw coming); hits.telegraphedShare: damage from attacks that have a tell.
