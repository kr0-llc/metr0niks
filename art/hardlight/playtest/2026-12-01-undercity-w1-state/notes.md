# w1-state (A4): no change, State kit is retired

Finding: UndercityState.KitShown = false since cb1f95196 (kr0 dropped the ASSET-104 State kit, "Pull them out"). UndercityStateView.Make returns null,
UcStateRefs.asset is empty and the GLBs are in art/drafts/ASSET-104/_retired. Nothing from UndercityState.cs, UndercityState.View.cs or UcStateRefs.cs
renders in the Undercity, so no frame (r6, a6, e3, a4, c1) can show one of its banners, masts or screens. No frames were shot (k2 frames are already the "after" for this module).

The State notices visible in frames come from other builders' files:
- "boards state" (12 renderers, k2 run.log census) and the red/white wall boards: Billboards*/UndercityPlan.Signs (A3/A5 owners).
- "UNITY IS MANDATORY" hologram (HoloSlogan): UndercityLandmark.cs:44 and Landmark.Holos/Screens.
- The 7 lane masts in k2 (run.log "UCCR screens wall 3 mast 7") are Landmark ad masts and the transit deck's own, not StCam masts.
- The plaza pink/cyan cross sign (a6) is not in a State file; likely the hospital/civic glow in UndercityKitView.cs (:336/:374 already map pink/cyan to State red/grey on civic lots) or a Landmark holo.

Dormant plan audit (no edits): banner = st-banner 12 x 7 m at scale 2 = 24 x 14 m centred 44 m up on a 72 m fortress face (33% of the face, whole, faces -x toward the slums);
State palette constants are red e5301e, gunmetal, concrete, white lens, sodium ff9a2e: no pink or cyan anywhere in the three files.
Crossing masts (StCam site 0) are 1.2 m inside the junction box edge (in the 3 m margin, not the lane); overpass masts (site 1) are on the deck.
