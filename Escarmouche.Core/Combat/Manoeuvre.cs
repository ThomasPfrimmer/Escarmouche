namespace Escarmouche.Core.Combat;

/// <summary>Ordre donné à un combattant dans un duel, pour un tour.</summary>
public enum Manoeuvre
{
    /// <summary>Cherche à gagner l'avantage.</summary>
    Attaquer,

    /// <summary>Réduit l'avantage adverse, sans pouvoir en gagner.</summary>
    Parer,

    /// <summary>Réduit davantage l'avantage adverse, mais cède du terrain.</summary>
    Rompre,

    /// <summary>Peut renverser l'avantage adverse, ou l'aggraver en cas d'échec.</summary>
    ContreAttaquer,
}
