using Godot;
using Speedway.Core;

namespace Speedway.Game;

// Both cameras move in the reference frame of the oval. The rider and bike keep
// their independent lean, pitch, rut motion and steering animations.
internal sealed class RideCamera
{
    internal enum Mount { Chase, Front, Rear }
    public Vector3 Eye { get; private set; }
    public Vector3 Aim { get; private set; }

    public static Vector3 Anchor(TrackState track, double distance, double lane)
    {
        var point = track.Position(distance, lane, false);
        return new Vector3(point.X, point.Y, point.Z);
    }

    public static Vector3 Along(TrackState track, double distance, double lane)
    {
        var chord = Anchor(track, distance + 3, lane) - Anchor(track, distance - 3, lane);
        chord.Y = 0;
        return chord.Normalized();
    }

    Vector3 lastAnchor;

    public void Follow(TrackState track, double distance, double lane, Mount mount, double dt, bool cut, Vector3? riderRoot = null)
    {
        var anchor = Anchor(track, distance, lane);
        var heading = Along(track, distance, lane);
        Vector3 goalEye, goalAim;
        if (mount == Mount.Chase)
        {
            goalEye = anchor - heading * 5.85f + Vector3.Up * 2.12f;
            goalAim = Anchor(track, distance + 4.5, lane) + Vector3.Up * .81f;
        }
        else
        {
            int sign = mount == Mount.Rear ? -1 : 1;
            var root = riderRoot ?? (anchor - heading * (float)RacingSpace.NoseOffset);
            anchor = root;
            goalEye = root + heading * (.36f * sign) + Vector3.Up * (1.44f * (float)RacingSpace.ModelScale);
            goalAim = goalEye + heading * (sign * 9f) - Vector3.Up * .45f;
        }

        // Identical time constants keep pitch stable when the physics step and
        // render frame have different cadences. Cut when switching rider or view.
        float blend = cut ? 1f : (float)(1 - Math.Exp(-Math.Max(0, dt) * (mount == Mount.Chase ? 14 : 28)));
        if (!cut && mount != Mount.Chase)
        {
            Vector3 travel = anchor - lastAnchor;
            travel.Y = 0;
            Eye += travel;
            Aim += travel;
        }
        lastAnchor = anchor;
        Eye = Eye.Lerp(goalEye, blend);
        Aim = Aim.Lerp(goalAim, blend);
    }
}
