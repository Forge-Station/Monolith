using Content.Shared._FarHorizons.StarSystem;

namespace Content.Client._FarHorizons.StarSystem;

/// <summary>Client half of the sector map. The approach overlay resolves the shared system through this.</summary>
public sealed class StarSystemMapSystem : SharedStarSystemMapSystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<StarSystemMapComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<StarSystemMapComponent, AfterAutoHandleStateEvent>(OnStateChanged);
    }

    private void OnStartup(Entity<StarSystemMapComponent> ent, ref ComponentStartup args)
    {
        ent.Comp.StarSystem = ent.Comp.System is { } system ? BuildPlanetarySystem(system) : null;
    }

    private void OnStateChanged(Entity<StarSystemMapComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        ent.Comp.StarSystem = ent.Comp.System is { } system ? BuildPlanetarySystem(system) : null;
    }
}
