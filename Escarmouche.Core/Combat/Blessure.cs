namespace Escarmouche.Core.Combat;

/// <summary>Gravité d'une blessure, ou état d'un combattant. Les valeurs sont ordonnées.</summary>
public enum Blessure
{
    Aucune,
    Legere,
    Grave,
    HorsDeCombat,
}

public static class BlessureExtensions
{
    /// <summary>
    /// État après une nouvelle blessure : la plus grave des deux l'emporte, mais une blessure
    /// qui n'aggraverait pas l'état le fait monter d'un cran.
    /// </summary>
    public static Blessure Aggraver(this Blessure etat, Blessure nouvelle)
    {
        if (nouvelle == Blessure.Aucune || etat == Blessure.HorsDeCombat)
        {
            return etat;
        }

        return nouvelle > etat ? nouvelle : etat + 1;
    }
}
