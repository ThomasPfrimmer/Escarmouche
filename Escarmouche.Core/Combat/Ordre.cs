namespace Escarmouche.Core.Combat;

/// <summary>Manœuvre et points consacrés à un adversaire.</summary>
public readonly record struct Affectation(Manoeuvre Manoeuvre, double Points);

/// <summary>Ordre d'un combattant pour un tour.</summary>
public sealed record Ordre
{
    /// <summary>Hors du corps à corps uniquement. Sans destination, le combattant reste sur place.</summary>
    public Position? Destination { get; init; }

    /// <summary>
    /// Recule face à tous les adversaires à la fois. Les affectations sont alors ignorées
    /// et les points partagés à égalité en défense.
    /// </summary>
    public bool Rompt { get; init; }

    /// <summary>Suit un adversaire attaqué s'il rompt, à condition de n'avoir que lui au contact.</summary>
    public bool Suit { get; init; } = true;

    /// <summary>
    /// Affectations par indice d'adversaire. Contre un adversaire absent, seule la défense de base protège.
    /// </summary>
    public IReadOnlyDictionary<int, Affectation> Affectations { get; init; } = new Dictionary<int, Affectation>();

    public double PointsAffectes => Affectations.Values.Sum(a => a.Points);

    /// <summary>Points investis pour attaquer cet adversaire, ou zéro si l'ordre n'est pas de l'attaquer.</summary>
    public double PointsAttaque(int adversaire) =>
        !Rompt && Affectations.GetValueOrDefault(adversaire) is { Manoeuvre: Manoeuvre.Attaquer } affectation
            ? affectation.Points
            : 0;

    public Ordre Affecter(int adversaire, Affectation affectation) =>
        this with { Affectations = new Dictionary<int, Affectation>(Affectations) { [adversaire] = affectation } };
}
