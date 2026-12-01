# Dao's city map briefings (draft)

Status: **proposed** (implementer draft, 2026-11-30), for the lore-writer (critic: generate 5, keep 3) and kr0. Rule: [GDD-D231](../../../decisions/gdd-decisions.md). Speaker: `char.dao-mandela` (dry, fast, counts in scrap). In game: `unity/Assets/Hardlight/Resources/Text/dao-map.json` (this file is a copy; change both together).

A click on Dao's feed on the city map gives the next line for what is selected; the 4th click in a run with no 20 s gap gives a joke. Checks: no "wave" in Uplink lines (GDD-D228), no "alert" or "crackdown" anywhere (GDD-D191, D234), at most 100 characters a line. Lore: `char.dao-mandela`, `char.spooky-j`, `char.dz33`, `place.garage`, `place.night-bazaar`, `char.the-defector`.

Revised 2026-11-30 after the critic round (`feedback/synthetic/critic/2026-11-30-dao-city-map.verdicts.json`): garage lines 1 and 4, the Warden's size, Sabotage's site count, four jokes replaced.

## `garage`: The Krew's garage (selected on the orbit)

- Krew's garage. Spooky J's bench, Dz33's rig.
- Buy parts off Spooky J's list. Scrap sitting in the bank never shot anybody.
- Dz33 calibrates your Netsight in the garage. Fit the powers you'll actually press.
- No garage refits mid-op.

## `op`: Any op on the orbit (after its own lines)

- One op at a time. Lose any mission, you lose the op. Back to step one, fresh armour.
- Armour carries from mission to mission. What you lose on step one, step two never sees.
- Every op ends on the district's Uplink. Take it and the district is ours for good.

## `op.1`: Orbit: op 1, Undercity

- Undercity. A Liberation, then a ?, then their Uplink. The Juggernaut waits at the end.
- Take one block, flip their Uplink, and the Undercity is Krew-held. Cheapest district in town.
- Juggernaut guards the Undercity Uplink. Big, knuckle-walker. Its chest core is the price tag.

## `op.2`: Orbit: op 2, Foundry Belt

- Foundry Belt. Convoy, ?, Sabotage, ?, Uplink. The Warden sits on that Uplink.
- The Warden is a crab you can walk under. Strip the riders, break the legs.
- Foundry lanes are rigged: slag, drops, live floors. Shoot one lit, let it work for free.

## `op.3`: Orbit: op 3, Ministry Core (not built)

- Ministry Core. A sniper on every block. Two Sabotages and a Convoy before their Uplink.
- Ministry Uplink has a big sniper team on it. Move cover to cover or pay in armour.
- Not built yet. When it is, bring a frame that can eat a sniper round.

## `op.4`: Orbit: op 4, Glass Quarter (not built)

- Glass Quarter. Megacorp drones fire in pairs. Kill one, the other's still aiming.
- Glass Quarter Uplink: a sniper team and a Juggernaut. Last door in the city.
- Not built yet. Last stop on the route, biggest payday. We'll get there.

## `liberation`: District: a Liberation step

- Liberation. Take the zone and hold it through five waves. Stand in it and it fills.
- Three State cameras watch the zone. One hit each. No LIBERATED while one stands.
- Each wave's side is called before it lands. Red arc on the ring. Face that way.
- A State unit standing in the zone stops the fill. Clear it out and the bar moves again.

## `uplink`: District: any Uplink raid step (after the district's own)

- Uplink raid. Splice three relays, hack the terminal, kill the boss, charge the zone.
- The State streams units at you from the drop. The longer you take, the heavier it gets.
- Every splice brings a response. Fight it or run past it. The hack only needs three splices.
- Hold E to splice. Get shoved, you keep the progress. Get downed, you splice nothing.

## `uplink.1`: District: the Undercity Uplink

- Undercity relays: a slum roof, the overpass, the megablock row. Your order, your walk.
- Juggernaut lands 8 seconds after the hack. Chest core opens after it blocks. Hit it there.

## `uplink.2`: District: the Foundry Belt Uplink

- Foundry relays: the smelter yard, the furnace catwalk roof, under the plate gantry.
- Warden lands after the hack. Break all four legs and it drops on its belly.

## `sabotage`: District: a Sabotage step

- Sabotage. Plant charges at the guarded supports. Hold E at each, then get clear.
- The State will try to disarm a planted charge. Cover it till it blows.
- An alarm brings a response. A second alarm brings a double one. Plant quiet if you can.

## `convoy`: District: a Convoy step

- Convoy. The truck rolls only with a pilot within 12 metres. Lose the truck, lose the op.
- Firewall clock. Dz33 holds the truck's firewall; each checkpoint buys time. At zero it's overtime, and overtime is short.
- Clampers bolt the truck in place. Kill the clamper first, or shoot the clamp off fast.
- Truck runners go for the truck, not you. Hit one and it turns on you instead.

## `stop`: District: a ? (Unknown stop)

- That's a ?. You find out on arrival: a Chapel, the Night Bazaar or the Defector.
- A Chapel repairs free and offers a vow. The Night Bazaar sells one weapon, repairs for scrap.
- The Defector sells deals, no repair. Read the cost before you sign.
- One choice a visit: take it or walk on. Quit there and the op keeps.

## Jokes (4th click on, each under 20 s after the last)

- Click me one more time and I bill you. Per click. In scrap.
- Clicks don't buy parts. Scrap buys parts. You're spending the wrong one.
- That feed is forty percent feed. The rest is you, tapping the glass.
- I don't ask where parts come from. I'm starting to ask where you came from.
- Tap again and it's a fee. Talking is free. Silence costs extra.
- This feed is for planning. Right now it's for watching you click.
