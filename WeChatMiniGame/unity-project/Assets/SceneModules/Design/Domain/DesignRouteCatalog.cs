using System;
using System.Collections.Generic;
using InkStone.SceneModules.Design.Contracts;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Design
{

public static class DesignRouteCatalog
{
    public const string ClassicRouteId = "design.plain-rectangle";
    public const string LandscapeRouteId = "design.landscape";

    private static readonly DesignOptionSnapshot[] Routes =
    {
        new(
            ClassicRouteId,
            "经典端砚",
            "遵循端砚传统形制，以端正实用的砚堂与简洁边饰呈现石材本色。"),
        new(
            LandscapeRouteId,
            "山水端砚",
            "顺应石形构成山水意境，以层次化雕刻表现自然景观与石材纹理。")
    };

    public static IReadOnlyList<DesignOptionSnapshot> All { get; } = Array.AsReadOnly(Routes);
}
}
