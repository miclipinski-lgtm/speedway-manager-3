using Godot;
using Speedway.Core;

namespace Speedway.Game;

// A single stereo stream belongs to the view, so changing heats or leaving
// the stadium cannot leave sound playing in the club or start another mix.
public partial class RaceAudio : AudioStreamPlayer
{
    static bool muted;
    TrackView view = null!;
    readonly SpeedwayMix mix = new();
    readonly Vector2[] samples = new Vector2[256];
    AudioStreamGeneratorPlayback? playback;
    int capacity;

    public override void _Ready()
    {
        view = GetParent<TrackView>();
        if (AudioServer.GetDriverName() == "Dummy" && !OS.HasFeature("movie")) return;
        Stream = new AudioStreamGenerator
        {
            MixRateMode = AudioStreamGenerator.AudioStreamGeneratorMixRate.Custom,
            MixRate = SpeedwayMix.Rate,
            BufferLength = .15f
        };
        Play();
        playback = GetStreamPlayback() as AudioStreamGeneratorPlayback;
        capacity = playback?.GetFramesAvailable() ?? 0;
    }

    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.M }
            && view.IsVisibleInTree() && !IsQueuedForDeletion())
            muted = !muted;
    }

    public override void _Process(double delta)
    {
        if (playback == null || view.Session == null) return;
        bool throttle = Input.IsPhysicalKeyPressed(Key.Up)
            || (view.Session.Home.Year < 2028 && Input.IsPhysicalKeyPressed(Key.W));
        mix.Update(view.Session, view.FocusBike?.Starter.Rider.Id, view.CameraMode, throttle,
            view.MaintenanceActive, muted || !view.IsVisibleInTree(), (float)delta, view.FollowRiderId!=null);
        // Keep the generator ahead of rendering without making a second
        // thread enter the audio server during a scene change or shutdown.
        const int target = SpeedwayMix.Rate / 10;
        int frames = playback.GetFramesAvailable() - Math.Max(0, capacity - target);
        while (frames >= samples.Length)
        {
            mix.Render(samples);
            if (!playback.PushBuffer(samples)) break;
            frames -= samples.Length;
        }
    }
}

internal sealed class SpeedwayMix
{
    public const int Rate = 32000;
    readonly Motor[] motors = [new(0), new(1), new(2), new(3)];
    readonly Ambience left = new(0xe4dec781), right = new(0x371da92f);
    // Two different returns from the opposite stands.
    readonly float[] reflectionL = new float[1811], reflectionR = new float[2477];
    int echoL, echoR;
    RaceSimulation? previous;
    int restarts, passes, incidents;
    double sequence;
    bool racing, finished;
    float stillTime, crowdLift, snap, impact, wind, gravel, audience, volume;
    float windGoal, gravelGoal, crowdGoal, master, helmetGoal, helmet;
    Vector2 muffled;

    public void Update(MatchSession session, string? riderId, int camera, bool throttle,
        bool maintenance, bool mute, float dt, bool riderControlled=true)
    {
        var race = session.Race;
        if (race != previous || restarts != (race?.Restarts ?? 0))
        {
            previous = race;
            restarts = race?.Restarts ?? 0;
            passes = race?.Passes.Count ?? 0;
            incidents = race?.Incidents.Count ?? 0;
            racing = race?.StartPhase == StartPhase.Racing;
            finished = race?.Complete ?? false;
            stillTime = 0;
        }
        bool live = race != null && !maintenance && !race.Complete && !race.NeedsRestart;
        stillTime = live && sequence == race!.SequenceTime ? stillTime + dt : 0;
        sequence = race?.SequenceTime ?? 0;
        master = mute || stillTime > .09f ? 0 : 1;
        crowdLift *= MathF.Exp(-dt * .85f);
        bool aboard = camera == 7;
        helmetGoal = aboard ? .58f : 0;
        bool broadcast = camera is 0 or 1;
        windGoal = gravelGoal = 0;
        foreach (var motor in motors) motor.Target = Vector2.Zero;
        if (race != null)
        {
            if (!racing && race.StartPhase == StartPhase.Racing)
            {
                snap = 1;
                crowdLift = .65f;
                racing = true;
            }
            if (race.Passes.Count > passes || (!finished && race.Complete)) crowdLift = 1;
            if (race.Incidents.Count > incidents)
            {
                if (race.Incidents[^1].Impact > 0) impact = 1;
                else snap = 1;
                crowdLift = .85f;
            }
            passes = race.Passes.Count;
            incidents = race.Incidents.Count;
            finished = race.Complete;
        }
        crowdGoal = (live ? .11f : .07f) + .36f * crowdLift;
        if (broadcast) crowdGoal *= 1.35f;
        if (aboard) crowdGoal *= .68f;
        if (!live || race!.Bikes.Count == 0) return;

        Bike? player = null, home = null;
        foreach (var bike in race.Bikes)
        {
            if (bike.Starter.Rider.Id == riderId) player = bike;
            if (bike.Starter.Number >= 9 && !bike.RemovedFromTrack) home ??= bike;
        }
        var focus = player ?? home ?? race.Bikes[0];
        var soil = session.Track.Sample(focus.Distance, focus.Lane);
        float speed = Math.Clamp((float)focus.Speed / 30f, 0, 1.2f);
        if (!focus.Fell && !focus.RemovedFromTrack)
        {
            windGoal = speed * speed * (aboard ? .26f : broadcast ? .035f : .125f);
            gravelGoal = speed * (float)(.02 + soil.Loose * .18 + focus.RoostLoad * .46
                + focus.Slip * .25 + Math.Abs(focus.RutDisturbance) * 2 + focus.CurbScrub * .06);
            gravelGoal *= (float)(1.15 - .6 * soil.Moisture) * (broadcast ? .35f : 1);
        }
        foreach (var bike in race.Bikes)
        {
            if (bike.Excluded || bike.RemovedFromTrack || bike.Fell || bike.Retired) continue;
            int gate = bike.Gate;
            var motor = motors[gate];
            float along = (float)Math.IEEERemainder(bike.Distance - focus.Distance, session.Track.Length);
            float side = (float)(bike.Lane - focus.Lane);
            float range = MathF.Sqrt(along * along + side * side);
            float pan = side / (2 + range);
            float gain = bike == focus ? 1f : .64f / (1 + .145f * range);
            if (broadcast)
            {
                float x = session.Track.Position(bike.Distance, bike.Lane, false).X;
                pan = camera == 0 ? x / 110 : Math.Clamp(-along / 32, -.75f, .75f);
                gain = camera == 0 ? .29f : .46f;
            }
            if (bike.FinishTime != null) gain *= .22f;
            motor.Target = new Vector2(MathF.Sqrt(1 - pan), MathF.Sqrt(1 + pan)) * gain;
            float radial = (float)((bike.Speed - focus.Speed) * along
                + (bike.LateralSpeed - focus.LateralSpeed) * side) / (range + .5f);
            float doppler = Math.Clamp(342 / (342 + radial), .91f, 1.1f);
            // Before the tapes rise, the physics deliberately keeps throttle at zero.
            float rev = (float)bike.Throttle;
            if (!racing)
            {
                float phase = (float)sequence * (5.6f + gate * .63f) + gate * 2;
                float blip = .5f + .5f * MathF.Sin(phase + .84f * MathF.Sin(phase * .4f));
                rev = bike == player && riderControlled ? (throttle ? 1 : 0)
                    : race.GreenLightOn ? .92f + .08f * blip : .053f + (.33f+.31f*MathF.Sin(phase*.23f+gate*3))*blip*blip;
            }
            motor.Load = rev;
            float spin = Math.Clamp((float)bike.Slip*1.45f,0,1);
            motor.Spin = spin;
            // PZM training example: 44/18 primary and 60/16 final drive.
            // One combustion pulse per 720 degrees. Slip here is an estimate,
            // not a measured wheel speed. No independent throttle or yaw RPM boost.
            const float ratio = (44f*60)/(18*16);
            float free = 2180 + 8610*rev + (95+65*rev)*MathF.Sin((float)sequence*(9.1f+gate)+gate);
            float rpm = free;
            if (racing && bike.Speed > .02)
            {
                float rolling = (float)bike.Speed*60*ratio/(MathF.Tau*SpeedwayWheels.RearRadius);
                float slide = Math.Clamp((float)Math.Abs(bike.SlipAngle)*1.6f,0,1);
                float tyre = rolling*(1+rev*(.055f+.32f*spin+.12f*slide));
                float engaged = Mathf.SmoothStep(2,23,(float)bike.Speed);
                float clutch = 2180+rev*Mathf.Lerp(7570,4450,engaged);
                rpm = Math.Max(tyre,clutch);
            }
            motor.Rpm = Math.Min(13500, rpm) * doppler;
        }
    }

    internal float EngineSpeed(int gate)=>motors[gate].Rpm;
    public void Render(Span<Vector2> output)
    {
        for (int i = 0; i < output.Length; i++)
        {
            Vector2 dry = Vector2.Zero;
            foreach (var motor in motors) dry += motor.Tick();
            wind += .001f * (windGoal - wind);
            gravel += .0018f * (gravelGoal - gravel);
            audience += .00023f * (crowdGoal - audience);
            volume += .002f * (master - volume);
            float l = left.Tick(audience, wind, gravel, snap, impact);
            float r = right.Tick(audience, wind, gravel, snap, impact);
            snap *= .99855f;
            impact *= .99977f;
            float a = reflectionL[echoL], b = reflectionR[echoR];
            reflectionL[echoL] = dry.Y + l + b * .32f;
            reflectionR[echoR] = dry.X + r + a * .29f;
            if (++echoL == reflectionL.Length) echoL = 0;
            if (++echoR == reflectionR.Length) echoR = 0;
            Vector2 direct = new(Limit(dry.X + l + a * .156f), Limit(dry.Y + r + b * .15f));
            muffled += .22f * (direct - muffled);
            helmet += .001f * (helmetGoal - helmet);
            output[i] = (direct + helmet * (muffled - direct)) * volume;
        }
    }

    static float Limit(float x) => x / MathF.Sqrt(1 + x * x);

    // Local noise sources stay independent of physics and its seeded replay.
    struct Noise(uint seed)
    {
        uint state = seed;
        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (int)state * (1f / 2147483648f);
        }
    }

    // Single-cylinder four-stroke. Two pressure paths, an induction stroke
    // and a short mechanical click share the same 720 degree cycle.
    // Each strip stores consecutive combustion cycles, each resampled to
    // 256 points. Read at crank phase, so the recorded layers follow the
    // clutch without a gear shift or the pitch reset of a looping WAV.
    static readonly float[][] recordings=LoadRecordings();
    static float[][] LoadRecordings()
    {
        const string file="res://Assets/Audio/trackside.bin";
        if(!Godot.FileAccess.FileExists(file)) return [];
        using var buffer = new System.IO.MemoryStream(Godot.FileAccess.GetFileAsBytes(file));
        using var reader = new System.IO.BinaryReader(buffer);
        var strips=new float[5][];
        for(int i=0;i<strips.Length;i++){
            int n=reader.ReadInt32()*256;
            var strip=new float[n+1];
            for(int j=0;j<n;j++)strip[j]=reader.ReadInt16()/32768f;
            strip[n]=strip[0];strips[i]=strip;
        }
        return strips;
    }

    sealed class Motor
    {
        public float Load, Rpm, Spin;
        public Vector2 Target;
        Vector2 gain;
        Noise noise;
        readonly float tone;
        readonly float[] pipe = new float[128], inlet = new float[96];
        readonly int port, stack;
        int tap, suction, skip, cycles;
        float cutoff, exhaustBody, metallic, pulseWeight;
        float At(int band)
        {
            var strip=recordings[band];
            int i=cycles%((strip.Length-1)/256)*256;
            float p=phase*256;
            i+=(int)p;
            return strip[i]+(strip[i+1]-strip[i])*(p-(int)p);
        }
        float phase, rpm = 2450, load, level, flutter, exhaust, air, shell, dc, oldLoad;
        float pulse, pop, tremor, spin, pickup, last, click, gear, chain;
        Resonance bark, chest, rasp, honk, tappet;
        struct Resonance
        {
            readonly float a,b,scale;
            float y,z;
            public Resonance(float hz,float bw)
            {
                float r=MathF.Exp(-MathF.PI*bw/Rate);
                a=2*r*MathF.Cos(MathF.Tau*hz/Rate);b=r*r;
                scale=(1-r)*2;
            }
            public float Filter(float x)
            {
                float m=a*y-b*z+x;
                float r=(m-z)*scale;
                z=y;y=m;
                return r;
            }
        }
        public Motor(int gate)
        {
            noise = new((uint)(14313 + 6198 * gate));
            phase = .21f * gate;
            cycles=gate*123;
            tone = 1+new[]{-.041f,.029f,-.009f,.051f}[gate];
            port=(int)(105/tone); stack=(int)(65/tone);
            chest=new(139*tone,91);
            bark=new(438*tone,218);
            rasp=new(1440*tone,720);
            honk=new(708*tone,265);
            tappet=new(3430*tone,1180);
        }
        public Vector2 Tick()
        {
            gain += (Target - gain) * .0014f;
            if (gain.X + gain.Y < .0001f) return Vector2.Zero;
            spin += (Spin-spin)*.00057f;
            load += (Load - load) * .00068f;
            rpm += (Rpm - rpm) * (Rpm>rpm ? .00048f : .00031f);
            float n=noise.Next();
            tremor+=.0017f*(n-tremor);
            phase += rpm * (1 + flutter + tremor*(.084f+.17f*spin)) / (120 * Rate);
            if(phase>=1)
            {
                phase-=1;
                cycles++;
                // Uneven combustion on overrun, ignition cut at the hard limit.
                bool cut=rpm>13380 && skip==0;
                skip=cut?2:Math.Max(skip-1,0);
                if(cut)rpm-=355;
                float burn=.34f+.66f*load;
                if(oldLoad-load>.17f && rpm>6100)pop=.8f;
                oldLoad=load;
                level=cut?0:burn*(1+(.12f+.21f*(1-load)+.06f*spin)*noise.Next());
                flutter=(.008f+.026f*(1-load)+.015f*spin)*noise.Next();
                pulse=level;
                exhaust=level;
                click=1;
            }
            // Blowdown has a very steep front and a turbulent open-valve tail.
            // Reinjection models the pressure return from the end of the pipe.
            air+=.39f*(n-air);
            float blast=pulse+exhaust*(air*.54f+n*.15f)+pop*(.55f+n*.88f);
            pulse*=.878f;exhaust*=.990f;pop*=.952f;
            float reflection=pipe[tap];
            shell+=.53f*(reflection-shell);
            pipe[tap]=blast-shell*.55f;
            if(++tap==port)tap=0;
            float exit=blast+.62f*reflection;
            float draw=Math.Max(0,1-MathF.Abs(phase-.424f)*7.5f);
            float induction=(draw*(.7f+air*1.29f)+n*.035f)*(.23f+load*.77f);
            float returning=inlet[suction];
            inlet[suction]=induction-.47f*returning;
            if(++suction==stack)suction=0;
            float breathing=honk.Filter(induction+returning*.65f);
            float thud=chest.Filter(exit);
            float middle=bark.Filter(exit);
            float edge=rasp.Filter(exit);
            float valve=tappet.Filter((n-air)*(click+.11f*draw));
            click*=.964f;
            float high=Mathf.Clamp((rpm-5800)/6400,0,1);
            // Chain and valve train follow crank speed while intake and exhaust
            // resonances remain fixed. Throttle closure exposes the mechanical note.
            float angle=phase*MathF.Tau;
            float drive=MathF.Sin(4*angle+.17f*middle)+.44f*MathF.Sin(8*angle+spin*.57f)+.28f*MathF.Sin(12*angle);
            gear+=.33f*(drive-gear);
            chain+=.18f*(MathF.Sin(18*angle+.35f*gear)-chain);
            float raw=.69f*thud+1.22f*middle+.58f*edge+.34f*breathing+.16f*valve+.32f*exit
                +(.035f+.094f*high)*gear*(.4f+level)+(.19f-.086f*load)*high*chain;
            // Saturation occurs before the silencer. Retain the sharp attack
            // while removing DC and rolling off the highest mechanical hiss.
            raw=raw/(.68f+MathF.Abs(raw)*.76f);
            dc+=.009f*(raw-dc);
            pickup+=.57f*(raw-dc-pickup);
            float signal=pickup+.23f*(pickup-last);
            last=pickup;
            if(recordings.Length==0)return gain*(signal*.56f);
            // Crossfade real exhaust takes as the throttle opens. Keep the
            // intake, occasional missed ignition and chain from the physical model.
            float hz=rpm/120;
            float r=hz<39 ? Mathf.Lerp(At(0),At(1),Mathf.SmoothStep(22,39,hz)) :
                hz<68 ? Mathf.Lerp(At(1),At(3),Mathf.SmoothStep(39,68,hz)):
                Mathf.Lerp(At(3),At(4),Mathf.SmoothStep(73,112,hz)*.58f);
            float run=r+(At(2)-r)*(1-Mathf.SmoothStep(.02f,.64f,load))*.78f*Mathf.SmoothStep(21,41,hz);
            float pressure=run+.039f*gear+.123f*MathF.Sin(angle-.55f)+.076f*MathF.Sin(2*angle+1.12f);
            cutoff+=.035f*(pressure-cutoff);
            exhaustBody+=.235f*(pressure-exhaustBody);
            metallic+=.58f*(pressure-metallic);
            pulseWeight+=.005f*((level==0?.23f:1)-pulseWeight);
            float motor=(1.16f*exhaustBody+.34f*cutoff+1.18f*(metallic-exhaustBody)+.65f*(pressure-metallic))
                *(.32f+.51f*load+.20f*high)*pulseWeight;
            return gain*(motor+.17f*signal+.009f*chain*high);
        }
    }


    sealed class Ambience(uint seed)
    {
        Noise noise = new(seed);
        float air, turbulence, smallStone, track, boom;
        // Independent, strongly band-limited crowd channels with broad
        // vocal resonances; a different interference pattern on each side.
        float throat, throatPrev, mouth, mouthPrev;
        public float Tick(float audience, float wind, float gravel, float snap, float impact)
        {
            float grain = noise.Next();
            float vocal = noise.Next();
            float chest = 1.952f * throat - .964f * throatPrev + .025f * vocal;
            throatPrev = throat;
            throat = chest;
            float shout = 1.883f * mouth - .944f * mouthPrev + .031f * vocal;
            mouthPrev = mouth;
            mouth = shout;
            air += .105f * (grain - air);
            turbulence += .022f * (air - turbulence);
            track += .55f * (grain - track);
            boom += .013f * (grain - boom);
            if (noise.Next() > 1 - gravel * .02f) smallStone = .7f + .3f * grain;
            smallStone *= .975f;
            return (chest + .64f * shout) * audience * .38f
                + (air + turbulence) * wind
                + (track - air) * (gravel + smallStone * .27f + snap * .63f)
                + (boom * 3 + .24f * track) * impact;
        }
    }
}



