namespace Escarmouche.Core.Combat;

/// <summary>Un combattant placé sur le terrain. Il est désigné par son indice dans l'affrontement.</summary>
public sealed record Pion(Combattant Combattant, Position Position, Cote Camp)
{
    public bool EstActif => !Combattant.EstHorsDeCombat;
}

/// <summary>Deux adversaires au contact, désignés par leur indice.</summary>
/// <param name="Jauge">Avantage : positif pour le premier, négatif pour le second.</param>
public sealed record Duel(int Premier, int Second, double Jauge = 0)
{
    public bool Concerne(int pion) => Premier == pion || Second == pion;

    public int Adversaire(int pion) => Premier == pion ? Second : Premier;

    /// <summary>Avantage vu du côté d'un des deux : négatif s'il est en difficulté.</summary>
    public double Avantage(int pion) => Premier == pion ? Jauge : -Jauge;
}

/// <summary>État d'un affrontement entre deux tours.</summary>
/// <param name="Tour">Nombre de tours joués.</param>
public sealed record EtatAffrontement(
    Terrain Terrain, IReadOnlyList<Pion> Pions, IReadOnlyList<Duel> Duels, int Tour = 0)
{
    public bool EstTermine => !ResteActif(Cote.Premier) || !ResteActif(Cote.Second);

    /// <summary>Camp vainqueur ; <c>null</c> si le combat continue ou si les deux camps sont tombés ensemble.</summary>
    public Cote? Vainqueur => (ResteActif(Cote.Premier), ResteActif(Cote.Second)) switch
    {
        (true, false) => Cote.Premier,
        (false, true) => Cote.Second,
        _ => null,
    };

    public IEnumerable<Duel> DuelsDe(int pion) => Duels.Where(d => d.Concerne(pion));

    public bool EstAuContact(int pion) => Duels.Any(d => d.Concerne(pion));

    private bool ResteActif(Cote camp) => Pions.Any(p => p.Camp == camp && p.EstActif);
}

/// <param name="Auteur">Indice de celui qui porte le coup.</param>
/// <param name="Cible">Indice de celui qui le reçoit.</param>
public sealed record CoupPorte(int Auteur, int Cible, Blessure Blessure);

/// <summary>Résultat d'un tour.</summary>
/// <param name="ContactsEtablis">Duels qui viennent de commencer.</param>
/// <param name="ContactsRompus">Duels interrompus parce que les adversaires se sont éloignés.</param>
public sealed record TourJoue(
    EtatAffrontement Etat,
    IReadOnlyList<CoupPorte> Coups,
    IReadOnlyList<Duel> ContactsEtablis,
    IReadOnlyList<Duel> ContactsRompus);
