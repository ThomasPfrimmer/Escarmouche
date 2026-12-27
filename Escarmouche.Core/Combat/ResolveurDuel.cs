namespace Escarmouche.Core.Combat;

public enum Cote
{
    Premier,
    Second,
}

/// <summary>Ce qu'un combattant engage dans un duel pour un tour.</summary>
/// <param name="Points">Points de capacité consacrés à ce duel : à l'attaque en attaquant, à la défense sinon.</param>
/// <param name="Defense">Défense de base, valable dans tous les duels.</param>
public readonly record struct Engagement(Manoeuvre Manoeuvre, double Points, double Defense)
{
    /// <summary>Sans point engagé, seule la défense de base protège. Rompre reste un vrai recul.</summary>
    public bool EstPassif => Points <= 0 && Manoeuvre != Manoeuvre.Rompre;

    public bool Attaque => Manoeuvre == Manoeuvre.Attaquer && !EstPassif;
}

public sealed record Coup(Cote Auteur, Blessure Blessure);

/// <param name="Jauge">Avantage après le tour : positif pour le premier, négatif pour le second.</param>
/// <param name="Coup">Coup porté pendant le tour, s'il y en a eu un.</param>
public sealed record ResultatTour(double Jauge, Coup? Coup);

/// <summary>
/// Résout un tour de duel au corps à corps. Sans état : l'appelant conserve la jauge
/// de chaque duel et applique les blessures.
/// </summary>
public sealed class ResolveurDuel(ReglesDuel regles)
{
    public ResultatTour Resoudre(double jauge, Engagement premier, Engagement second, Random alea)
    {
        jauge = (premier.Attaque, second.Attaque) switch
        {
            // Chaque attaque se mesure à la défense de base adverse : attaquer mollement découvre.
            (true, true) => jauge + Ecart(premier.Points - second.Defense, second.Points - premier.Defense) + Hasard(alea),
            (true, false) => Assaut(jauge, premier.Points, second, alea),
            (false, true) => -Assaut(-jauge, second.Points, premier, alea),
            _ => SansAssaut(jauge, premier, second),
        };

        Coup? coup = null;
        if (Math.Abs(jauge) >= regles.Seuil)
        {
            coup = new Coup(jauge > 0 ? Cote.Premier : Cote.Second, TirerBlessure(alea));
            jauge = 0;
        }

        return new ResultatTour(jauge, coup);
    }

    /// <summary>Un seul des deux attaque. L'avantage est vu du côté de l'attaquant.</summary>
    private double Assaut(double avantage, double attaque, Engagement defenseur, Random alea)
    {
        var bonus = defenseur.Manoeuvre switch
        {
            _ when defenseur.EstPassif => 0,
            Manoeuvre.Parer => regles.BonusParer,
            Manoeuvre.Rompre => regles.BonusRompre,
            _ => -regles.MalusContreAttaque,
        };
        var marge = Ecart(attaque, defenseur.Defense + defenseur.Points) - bonus + Hasard(alea);
        var contreAttaque = defenseur is { Manoeuvre: Manoeuvre.ContreAttaquer, EstPassif: false };

        if (marge >= 0)
        {
            return avantage + (contreAttaque ? marge * regles.AggravationContreAttaque : marge);
        }

        if (contreAttaque)
        {
            return -Math.Abs(avantage) + marge;
        }

        return Reduire(avantage, -marge);
    }

    /// <summary>Personne n'attaque : seul un défenseur en difficulté se rétablit.</summary>
    private double SansAssaut(double jauge, Engagement premier, Engagement second)
    {
        var enDifficulte = jauge > 0 ? second : premier;
        if (enDifficulte.EstPassif || enDifficulte.Manoeuvre == Manoeuvre.ContreAttaquer)
        {
            return jauge;
        }

        return jauge > 0 ? Reduire(jauge, regles.Recuperation) : -Reduire(-jauge, regles.Recuperation);
    }

    /// <summary>Réduit un avantage positif sans dépasser l'équilibre.</summary>
    private static double Reduire(double avantage, double reduction) =>
        avantage > 0 ? Math.Max(0, avantage - reduction) : avantage;

    private double Ecart(double force, double adverse) => (force - adverse) * regles.PoidsCapacite;

    /// <summary>Différence de deux tirages : les petits écarts sont plus fréquents que les grands.</summary>
    private double Hasard(Random alea) => (alea.NextDouble() - alea.NextDouble()) * regles.AmplitudeHasard;

    private Blessure TirerBlessure(Random alea)
    {
        var tirage = alea.NextDouble();
        if (tirage < regles.ProbabiliteHorsDeCombat)
        {
            return Blessure.HorsDeCombat;
        }

        tirage -= regles.ProbabiliteHorsDeCombat;
        if (tirage < regles.ProbabiliteGrave)
        {
            return Blessure.Grave;
        }

        tirage -= regles.ProbabiliteGrave;
        return tirage < regles.ProbabiliteLegere ? Blessure.Legere : Blessure.Aucune;
    }
}
