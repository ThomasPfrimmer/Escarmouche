namespace Escarmouche.Core.Combat;

/// <summary>
/// Paramètres d'équilibrage du duel, exprimés en points d'avantage sauf mention contraire.
/// Tout changement est à vérifier avec le projet Escarmouche.Simulation.
/// </summary>
public sealed record ReglesDuel
{
    public static ReglesDuel ParDefaut { get; } = new();

    /// <summary>Avantage à partir duquel le coup porte.</summary>
    public double Seuil { get; init; } = 4;

    /// <summary>Avantage gagné par tour pour chaque point d'écart de capacité.</summary>
    public double PoidsCapacite { get; init; } = 0.2;

    /// <summary>Écart maximal dû au hasard à chaque tour, dans un sens ou dans l'autre.</summary>
    public double AmplitudeHasard { get; init; } = 6;

    public double BonusParer { get; init; } = 1;

    public double BonusRompre { get; init; } = 2;

    /// <summary>Handicap de celui qui contre-attaque.</summary>
    public double MalusContreAttaque { get; init; } = 1;

    /// <summary>Multiplicateur du gain de l'attaquant quand la contre-attaque échoue.</summary>
    public double AggravationContreAttaque { get; init; } = 1.5;

    /// <summary>Avantage adverse effacé en parant ou en rompant quand personne n'attaque.</summary>
    public double Recuperation { get; init; } = 2;

    /// <summary>En points de capacité, comme pour une blessure grave.</summary>
    public double MalusBlessureLegere { get; init; } = 0.5;

    public double MalusBlessureGrave { get; init; } = 1.5;

    public double ProbabiliteLegere { get; init; } = 0.40;

    public double ProbabiliteGrave { get; init; } = 0.25;

    public double ProbabiliteHorsDeCombat { get; init; } = 0.10;

    public double Malus(Blessure etat) => etat switch
    {
        Blessure.Legere => MalusBlessureLegere,
        Blessure.Grave => MalusBlessureGrave,
        _ => 0,
    };
}
