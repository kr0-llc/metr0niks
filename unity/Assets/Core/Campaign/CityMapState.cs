using System;

namespace Metr0niks.Core
{
    // The city map's shared state (GDD-D230, the Ops Orbit map; plan "Ops Orbit city map (2026-11-30)", slice A; TDD-D56). Engine-free, so
    // its rules run in tier 1 and co-op (slice D) can send the same state through the host: views draw it and send intents (Apply); solo
    // applies an intent at once. Phase, district, viewed step, the ready mask and who is in the garage are the state (Encode/Decode); the
    // step rows, the deploy target and the button words come from the op table (Ops) and the pilot's OpProgress, never fixed text (GDD-D230 (5)).
    public enum MapPhase : byte { Orbit, District, Deploying }
    public enum MapIntent : byte { Pick, Dive, Orbit, View, Deploy, Cancel, Left }
    public enum StepMark : byte { Ahead, Current, Done }
    public enum RoomDeploy : byte { Wait, Start, Cancel }
    /// Why the room's selected district cannot deploy (the host's campaign decides; co-op room view).
    public enum DeployBlock : byte { None, Locked, OtherOp, ComingSoon }
    public enum DistrictState : byte { Locked, Open, Done }

    /// One step of a district's route as the map shows it: its index in the route, its kind and whether it is done, the op's current step or ahead.
    public struct StepRow
    {
        public int Index; public StepKind Kind; public StepMark Mark;
        public bool Unknown => Ops.IsRestStop(Kind);
        public bool Uplink => Kind == StepKind.Uplink;
    }

    public sealed class CityMapState
    {
        /// The Krew's garage node (GDD-D181) as a selection: district 0.
        public const int Garage = 0;
        public const int MaxSlots = 4, MaxSteps = 8, EncodedSize = 13;
        public const string ComingSoonLabel = "LOCKED · COMING SOON", DiveLabel = "DIVE IN", GarageLabel = "GO TO GARAGE", StopLabel = "REST STOP";

        // ---- the shared state (encoded)
        public MapPhase Phase;
        public int District;        // op id, or Garage
        public int Viewed;          // the step whose card shows (District phase)
        public byte Ready;          // bit n: pilot slot n pressed DEPLOY (GDD-D232 (4); solo never sets it)
        public byte InGarage;       // bit n: pilot slot n is in their own garage (GDD-D232 (5))
        public ushort Seq;          // +1 on every change, so a co-op machine drops an older state

        // ---- what the state is read against (never encoded; each machine sets its own)
        public OpProgress Progress;
        /// The garage beats are running (GDD-D181): every district is locked, only the garage opens.
        public bool Opening;
        /// Views built for op id (Runtime's OpFlow.Playable, the release gate). Null: every op's views are built.
        public Func<int, bool> Playable;

        // ---- districts

        public static DistrictState StateOf(OpProgress p, int id) =>
            p == null ? (id == Ops.FirstLight ? DistrictState.Open : DistrictState.Locked) : p.IsDone(id) ? DistrictState.Done : p.IsUnlocked(id) ? DistrictState.Open : DistrictState.Locked;

        public DistrictState State(int id) => Ops.Get(id) == null ? DistrictState.Locked : UseRoom ? RoomState(id) : Opening ? DistrictState.Locked : StateOf(Progress, id);

        // ---- the room view (co-op, GDD-D232 (2), (3); slice D fix pass M2): in a room every map reads the host's campaign, sent in the MapState,
        // never the pilot's own: district states, the op in progress and its step, the step the room plays (a ? is skipped in co-op,
        // OpFlow.RoomOp) and why the selected district cannot deploy. The host fills it each frame (FillRoom); a guest decodes it.
        public bool UseRoom;
        public byte RoomStates;         // 2 bits a district, op 1 in bits 0-1: DistrictState
        public int RoomOp, RoomStep, RoomPlay;
        public DeployBlock RoomBlock;
        DistrictState RoomState(int id) => (DistrictState)Math.Min(2, (RoomStates >> (2 * (id - 1))) & 3);
        /// Step i of op id is a ? the room skips (it plays RoomPlay after it).
        public bool Skipped(int id, int i) => UseRoom && RoomOp == id && i >= RoomStep && i < RoomPlay;

        /// The host's own campaign into the room view (read with the room view off). roomOp, roomPlay: OpFlow.RoomOp's stamp (0 none). True when
        /// the view changed (the seq moves, so every guest takes it).
        public bool FillRoom(int roomOp, int roomPlay)
        {
            bool was = UseRoom; UseRoom = false;
            byte st = 0; for (int id = 1; id <= Ops.Count && id <= 4; id++) st |= (byte)((int)State(id) << (2 * (id - 1)));
            int op = Progress != null && Progress.InOp ? Progress.Op : 0, step = op != 0 ? Progress.Step : 0;
            if (roomOp != op) roomPlay = step;
            var block = BlockFor(District);
            UseRoom = was;
            if (st == RoomStates && op == RoomOp && step == RoomStep && roomPlay == RoomPlay && block == RoomBlock) return false;
            RoomStates = st; RoomOp = op; RoomStep = step; RoomPlay = roomPlay; RoomBlock = block; Seq++;
            return true;
        }
        DeployBlock BlockFor(int id)
        {
            if (Progress == null || Ops.Get(id) == null || State(id) == DistrictState.Locked) return DeployBlock.Locked;
            if (OtherOpOn(id)) return DeployBlock.OtherOp;
            return DeployEnabled(id) ? DeployBlock.None : DeployBlock.ComingSoon;
        }

        bool ViewsBuilt(int id) => Playable == null || Playable(id);
        /// The op's rules are built but a step has no views (the release gate): it cannot start or resume.
        public bool Viewless(int id) => Ops.Startable(id) && !ViewsBuilt(id);
        bool OtherOpOn(int id) => UseRoom ? RoomOp != 0 && RoomOp != id : Progress != null && Progress.InOp && Progress.Op != id;
        bool InThisOp(int id) => UseRoom ? RoomOp == id : Progress != null && Progress.InOp && Progress.Op == id;

        /// An open or taken op this build cannot play: it says COMING SOON, in grey, and never dives (GDD-D230 (6)).
        public bool ComingSoon(int id) => State(id) != DistrictState.Locked && !OtherOpOn(id) && Unplayable(id);
        /// This build cannot play the op: a step has no views, or (not in progress) its district or a step kind is not built.
        public bool Unplayable(int id) => Viewless(id) || (!InThisOp(id) && !Ops.Startable(id));

        /// The orbit card's button can dive into the district: open, in progress or taken, and playable in this build. Never a locked or
        /// COMING SOON one, never the garage (its button is GO TO GARAGE).
        public bool CanDive(int id) => id != Garage && State(id) != DistrictState.Locked && !Unplayable(id);

        /// The orbit card's one button.
        public string OrbitLabel(int id) => id == Garage ? GarageLabel : State(id) == DistrictState.Locked ? "LOCKED" : Unplayable(id) ? ComingSoonLabel : DiveLabel;

        /// The district the map opens on: the garage in the opening, else the op in progress, else the lowest open op not taken, else op 1.
        public static int DefaultDistrict(OpProgress p, bool opening)
        {
            if (opening) return Garage;
            if (p == null) return Ops.FirstLight;
            if (p.InOp) return p.Op;
            for (int id = 1; id <= Ops.Count; id++) if (StateOf(p, id) == DistrictState.Open) return id;
            return Ops.FirstLight;
        }

        // ---- the route

        /// The step DEPLOY plays: the op's current step when it is in progress, else its first. Whatever card is viewed (GDD-D230 (7)).
        public int DeployStep(int id) => !InThisOp(id) ? 0 : UseRoom ? RoomPlay : Progress.Step;

        /// The district's route as step rows: done before the current step, the current step, ahead after it. A taken op that is not in
        /// progress shows every step done; a locked one every step ahead.
        public StepRow[] Rows(int id)
        {
            var op = Ops.Get(id); if (op == null) return new StepRow[0];
            var rows = new StepRow[op.Route.Length];
            bool locked = State(id) == DistrictState.Locked, taken = State(id) == DistrictState.Done && !InThisOp(id);
            int cur = DeployStep(id);
            for (int i = 0; i < rows.Length; i++)
            {
                var m = locked ? StepMark.Ahead : taken ? StepMark.Done : i < cur ? StepMark.Done : i == cur ? StepMark.Current : StepMark.Ahead;
                rows[i] = new StepRow { Index = i, Kind = op.Route[i], Mark = m };
            }
            return rows;
        }

        /// A ? stop is the op's next step: DEPLOY reads REST STOP and opens the stop with no rush (GDD-D230 (7)).
        public bool DeployIsStop(int id) => !UseRoom && InThisOp(id) && Progress.Step < Ops.Get(id).Route.Length && Ops.IsRestStop(Ops.Get(id).Route[Progress.Step]);

        /// The step card's DEPLOY button: DEPLOY · STEP n in an op in progress, START on a fresh op, SWEEP on a taken one, REST STOP when a ?
        /// is next; LOCKED, OP n IN PROGRESS or COMING SOON when it cannot go.
        public string DeployLabel(int id)
        {
            if (State(id) == DistrictState.Locked) return "LOCKED";
            if (UseRoom) return RoomBlock == DeployBlock.OtherOp ? $"OP {RoomOp} IN PROGRESS" : RoomBlock == DeployBlock.ComingSoon ? ComingSoonLabel : RoomBlock == DeployBlock.Locked ? "LOCKED" : InThisOp(id) ? $"DEPLOY · STEP {RoomPlay + 1}" : "START";
            if (OtherOpOn(id)) return $"OP {Progress.Op} IN PROGRESS";
            if (Viewless(id)) return ComingSoonLabel;
            if (InThisOp(id)) return DeployIsStop(id) ? StopLabel : $"DEPLOY · STEP {Progress.Step + 1}";
            if (!Ops.Startable(id)) return ComingSoonLabel;
            return Progress != null && Progress.IsDone(id) ? "SWEEP" : "START";
        }

        /// DEPLOY can be pressed: the district is open or taken, no other op is in progress, and it can start or resume.
        public bool DeployEnabled(int id) => UseRoom ? id == District && RoomBlock == DeployBlock.None : Progress != null && State(id) != DistrictState.Locked && !OtherOpOn(id) && !Viewless(id) && (Ops.Startable(id) || InThisOp(id));

        // ---- intents

        /// Resets the map for a fresh visit: orbit, the default district, its deploy step, no votes.
        public void Open()
        {
            Phase = MapPhase.Orbit; District = DefaultDistrict(Progress, Opening); Viewed = Ops.Get(District) != null ? DeployStep(District) : 0; Ready = 0; Seq++;
        }

        /// Applies an intent (arg: the district for Pick, the step for View). True when the state changed. Picking another district, diving and
        /// going back to orbit clear every vote (GDD-D232 (4)); viewing a step does not. Deploy moves to Deploying (the view plays the rush
        /// and then starts the step); a ? next is not a deploy (the view opens the stop). Cancel brings a failed deploy back; Left re-reads the
        /// deploy step after the op was left (LEAVE OP: back to step 1).
        public bool Apply(MapIntent k, int arg = 0)
        {
            switch (k)
            {
                case MapIntent.Pick:
                    if (Phase != MapPhase.Orbit || arg == District) return false;
                    if (arg != Garage && Opening && !UseRoom) return false;   // GDD-D181: only the garage until the opening is done
                    // kr0 report 29ed79b3: a locked district can be picked to read its card; Dive (CanDive) still refuses it
                    if (arg != Garage && Ops.Get(arg) == null) return false;
                    District = arg; Viewed = arg == Garage ? 0 : DeployStep(arg); Ready = 0; break;
                case MapIntent.Dive:
                    if (Phase != MapPhase.Orbit || !CanDive(District)) return false;
                    Phase = MapPhase.District; Viewed = DeployStep(District); Ready = 0; break;
                case MapIntent.Orbit:
                    if (Phase == MapPhase.Orbit) return false;
                    Phase = MapPhase.Orbit; Ready = 0; break;
                case MapIntent.View:
                    if (Phase != MapPhase.District || Ops.Get(District) == null || arg < 0 || arg >= Ops.Get(District).Route.Length || arg == Viewed) return false;
                    Viewed = arg; break;
                case MapIntent.Deploy:
                    if (Phase != MapPhase.District || !DeployEnabled(District) || DeployIsStop(District)) return false;
                    Phase = MapPhase.Deploying; break;
                case MapIntent.Cancel:
                    if (Phase != MapPhase.Deploying) return false;
                    Phase = MapPhase.District; break;
                case MapIntent.Left:
                    if (Ops.Get(District) == null) return false;
                    Viewed = DeployStep(District); Ready = 0; break;
                default: return false;
            }
            Seq++;
            return true;
        }

        /// A pilot's DEPLOY vote (co-op, slice D): on or off. True when it changed.
        public bool SetReady(int slot, bool on)
        {
            if (slot < 0 || slot >= MaxSlots) return false;
            byte b = (byte)(1 << slot), was = Ready;
            Ready = on ? (byte)(Ready | b) : (byte)(Ready & ~b);
            if (Ready != was) Seq++;
            return Ready != was;
        }
        public bool IsReady(int slot) => slot >= 0 && slot < MaxSlots && (Ready >> slot & 1) != 0;

        // ---- the co-op vote (GDD-D232 (4), slice D2): DEPLOY in a room is every connected pilot's vote; the host's map holds the votes

        /// A pilot's DEPLOY vote from the map: on only in the district (a vote is for the district on screen); off any time. True when it changed.
        public bool Vote(int slot, bool on) => (!on || Phase == MapPhase.District) && SetReady(slot, on);
        /// Every connected pilot (bit n: slot n) has voted, and at least one is connected.
        public bool AllReady(byte connected) => connected != 0 && (Ready & connected) == connected;
        public int ReadyCount(byte connected) { int n = 0; for (int s = 0; s < MaxSlots; s++) if ((connected >> s & 1) != 0 && IsReady(s)) n++; return n; }
        public static int Count(byte mask) { int n = 0; for (int s = 0; s < MaxSlots; s++) if ((mask >> s & 1) != 0) n++; return n; }
        /// The first connected pilot who has not voted (the WAITING ON name), or -1.
        public int FirstWaiting(byte connected) { for (int s = 0; s < MaxSlots; s++) if ((connected >> s & 1) != 0 && !IsReady(s)) return s; return -1; }
        /// The co-op DEPLOY words: DEPLOY · n/m READY until this pilot voted, then WAITING ON the first who has not (who: a slot's name).
        public string CoopDeployLabel(byte connected, int me, Func<int, string> who)
        {
            int n = ReadyCount(connected), m = Count(connected);
            if (!IsReady(me)) return $"DEPLOY · {n}/{m} READY";
            int w = FirstWaiting(connected);
            return w < 0 ? "DROPPING IN" : $"WAITING ON {(who != null ? who(w) : "PILOT " + (w + 1))}";
        }
        /// Who is in their own garage (GDD-D232 (5)): a pilot who leaves the map loses its vote. True when it changed.
        public bool SetInGarage(int slot, bool on)
        {
            if (slot < 0 || slot >= MaxSlots) return false;
            byte b = (byte)(1 << slot), was = InGarage;
            InGarage = on ? (byte)(InGarage | b) : (byte)(InGarage & ~b);
            if (on) SetReady(slot, false);
            if (InGarage != was) Seq++;
            return InGarage != was;
        }
        /// The room's connected pilots this frame (bit n: slot n). A change (a leave or a join) clears every vote, so a pilot who drops in the
        /// countdown never turns the others' votes into a smaller drop (slice D fix pass M3). True when votes were cleared.
        public bool SetConnected(byte mask)
        {
            bool first = !connectedKnown; connectedKnown = true;
            if (!first && mask == connected) return false;
            connected = mask;
            if (first || Ready == 0) return false;
            Ready = 0; Seq++; return true;
        }
        byte connected; bool connectedKnown;

        /// The host's call each frame (slice D2): Start the room's 3 s countdown when every connected pilot voted in the district and the host can
        /// deploy it; Cancel a deploy whose countdown stopped (an un-ready, a join, a pilot gone to the garage); else Wait.
        public RoomDeploy RoomCall(byte connected, bool countdownOn, bool canDeploy)
        {
            if (Phase == MapPhase.District && !countdownOn && canDeploy && AllReady(connected)) return RoomDeploy.Start;
            if (Phase == MapPhase.Deploying && !countdownOn) return RoomDeploy.Cancel;
            return RoomDeploy.Wait;
        }
        /// The room's countdown started: every machine plays the rush and the black (the host's own op checks were the game's). True when it changed.
        public bool CoopDeploy() { if (Phase != MapPhase.District) return false; Phase = MapPhase.Deploying; Seq++; return true; }

        public bool IsInGarage(int slot) => slot >= 0 && slot < MaxSlots && (InGarage >> slot & 1) != 0;

        // ---- the wire (TDD-D56: seq u16, phase, district, viewed step, ready mask, garage mask; the room view: district states, room op, its step,
        // the step it plays, the deploy block; one spare byte)

        public byte[] Encode() => new[] { (byte)(Seq & 0xff), (byte)(Seq >> 8), (byte)Phase, (byte)District, (byte)Viewed, Ready, InGarage, RoomStates, (byte)RoomOp, (byte)RoomStep, (byte)RoomPlay, (byte)RoomBlock, (byte)0 };

        /// Reads an encoded state into this one (the read-against fields are kept). Null, or what is wrong (nothing is changed then).
        public string Decode(byte[] b)
        {
            if (b == null || b.Length != EncodedSize) return "map state has the wrong size";
            if (b[2] > (byte)MapPhase.Deploying) return "unknown map phase";
            if (b[3] > Ops.Count) return "unknown district";
            if (b[4] >= MaxSteps || (Ops.Get(b[3]) != null && b[4] >= Ops.Get(b[3]).Route.Length)) return "viewed step past the route";
            if ((b[5] >> MaxSlots) != 0 || (b[6] >> MaxSlots) != 0) return "a pilot slot past the room";
            if (b[8] > Ops.Count || b[11] > (byte)DeployBlock.ComingSoon) return "unknown room op";
            var rop = Ops.Get(b[8]); if (b[9] >= MaxSteps || b[10] >= MaxSteps || (rop != null && (b[9] >= rop.Route.Length || b[10] >= rop.Route.Length)) || b[10] < b[9]) return "room step past the route";
            Seq = (ushort)(b[0] | b[1] << 8); Phase = (MapPhase)b[2]; District = b[3]; Viewed = b[4]; Ready = b[5]; InGarage = b[6];
            RoomStates = b[7]; RoomOp = b[8]; RoomStep = b[9]; RoomPlay = b[10]; RoomBlock = (DeployBlock)b[11];
            return null;
        }
    }
}
