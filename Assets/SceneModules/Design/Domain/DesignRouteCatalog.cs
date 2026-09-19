using System;
using System.Collections.Generic;
using InkStone.SceneModules.Design.Contracts;

namespace InkStone.SceneModules.Design
{

public static class DesignRouteCatalog
{
    public const string ClassicRouteId = "classic-inkstone";
    public const string LandscapeRouteId = "landscape-inkstone";

    private static readonly DesignProcess[] StandardProcesses =
    {
        DesignProcess.Carving,
        DesignProcess.Polishing,
        DesignProcess.Waxing
    };

    private static readonly DesignRoute[] Routes =
    {
        new(
            ClassicRouteId,
            "经典端砚",
            "遵循端砚传统形制，以端正实用的砚堂与简洁边饰呈现石材本色。",
            StandardProcesses),
        new(
            LandscapeRouteId,
            "山水端砚",
            "顺应石形构成山水意境，以层次化雕刻表现自然景观与石材纹理。",
            StandardProcesses)
    };

    public static IReadOnlyList<DesignRoute> All { get; } = Array.AsReadOnly(Routes);
}
}