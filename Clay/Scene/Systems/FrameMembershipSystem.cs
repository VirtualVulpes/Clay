using Armature.Scene;
using Armature.Scene.Systems;
using Clay.Scene.Components;

namespace Clay.Scene.Systems;

public sealed class FrameMembershipSystem : ISystem
{
    private const double EnterFactor = 0.95;
    private const double BodyFixedEnter = 0.5;
    private const double BodyFixedLeave = 1.0;

    private readonly World _world;

    public FrameMembershipSystem(World world) => _world = world;

    public void Update(float deltaTime)
    {
        foreach (var item in _world.Query<FrameStateComponent>())
        {
            ref var state = ref item.C1;
            if (state.Frame == Entity.Invalid) continue;

            var target = Decide(state);
            if (target == Entity.Invalid) continue;

            state.PendingFrame = target == state.Frame ? Entity.Invalid : target;
        }
    }

    private Entity Decide(in FrameStateComponent state)
    {
        var frame = _world.GetComponent<FrameWorldComponent>(state.Frame);
        var camPos = frame.Position + frame.Orientation * state.Position;

        var currentBody = Entity.Invalid;
        if (_world.HasComponent<CelestialComponent>(state.Frame))
            currentBody = state.Frame;
        else if (_world.TryGetComponent<BodyFrameLinkComponent>(state.Frame, out var link))
            currentBody = link.BodyFixed;

        var found = false;
        var best = Entity.Invalid;
        var bestSoi = 0.0;
        var bestDistance = 0.0;
        var bestRadius = 0.0;

        foreach (var body in _world.Query<CelestialComponent, FrameWorldComponent>())
        {
            var soi = body.C1.SoiRadius;
            var distance = (camPos - body.C2.Position).Length();
            var limit = body.Entity == currentBody ? soi : soi * EnterFactor;

            if (distance >= limit) continue;
            if (found && soi >= bestSoi) continue;

            found = true;
            best = body.Entity;
            bestSoi = soi;
            bestDistance = distance;
            bestRadius = body.C1.Radius;
        }

        if (!found) return Entity.Invalid;

        var link2 = _world.GetComponent<FrameLinkComponent>(best);
        var centered = Entity.Invalid;
        if (link2.Parent != Entity.Invalid &&
            _world.TryGetComponent<BodyFrameLinkComponent>(link2.Parent, out var bL) && bL.BodyFixed == best)
            centered = link2.Parent;

        if (centered == Entity.Invalid) return best;

        var altitude = bestDistance - bestRadius;
        var inBodyFixed = state.Frame == best;

        if (inBodyFixed)
            return altitude > bestRadius * BodyFixedLeave ? centered : best;

        return altitude < bestRadius * BodyFixedEnter ? best : centered;
    }
}