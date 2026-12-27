namespace Escarmouche.Core.Combat;

/// <summary>Distances en mètres. Valeurs provisoires, à ajuster en jouant.</summary>
public sealed record ReglesDeplacement
{
    public static ReglesDeplacement ParDefaut { get; } = new();

    /// <summary>Déplacement maximal par tour hors du corps à corps.</summary>
    public double DeplacementMax { get; init; } = 3;

    /// <summary>Distance à laquelle deux adversaires s'arrêtent et engagent le corps à corps.</summary>
    public double Portee { get; init; } = 1.5;

    /// <summary>Terrain cédé en rompant.</summary>
    public double Recul { get; init; } = 1.5;

    /// <summary>Distance minimale entre deux alliés à la fin d'un déplacement.</summary>
    public double Espacement { get; init; } = 0.9;
}
