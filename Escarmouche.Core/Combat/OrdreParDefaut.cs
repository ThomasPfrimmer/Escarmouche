namespace Escarmouche.Core.Combat;

public static class OrdreParDefaut
{
    /// <summary>Plus petite quantité de points affectée à un adversaire.</summary>
    public const double Pas = 0.5;

    /// <summary>Attaque, sauf si l'adversaire a déjà pris la moitié de l'avantage nécessaire.</summary>
    /// <param name="avantage">Avantage vu du côté du combattant : négatif s'il est en difficulté.</param>
    public static Manoeuvre Proposer(double avantage, ReglesDuel regles) =>
        avantage <= -regles.Seuil / 2 ? Manoeuvre.Parer : Manoeuvre.Attaquer;

    /// <summary>
    /// Répartit la capacité entre les duels. À plusieurs contre un, attaque au plus un adversaire,
    /// celui sur lequel l'avantage est le meilleur, et pare les autres.
    /// </summary>
    /// <param name="avantages">Avantage dans chaque duel, vu du côté du combattant.</param>
    public static Affectation[] Repartir(IReadOnlyList<double> avantages, double capacite, ReglesDuel regles)
    {
        if (avantages.Count == 0)
        {
            return [];
        }

        var cible = Enumerable.Range(0, avantages.Count).MaxBy(i => avantages[i]);
        var points = Partager(capacite, avantages.Count);
        return [.. avantages.Select((avantage, i) => new Affectation(
            i == cible ? Proposer(avantage, regles) : Manoeuvre.Parer, points[i]))];
    }

    /// <summary>Partage à parts égales, arrondies au pas ; le reste va aux premiers.</summary>
    public static double[] Partager(double capacite, int parts)
    {
        var pas = (int)Math.Floor(capacite / Pas + 1e-9);
        return [.. Enumerable.Range(0, parts).Select(i => (pas / parts + (i < pas % parts ? 1 : 0)) * Pas)];
    }
}
