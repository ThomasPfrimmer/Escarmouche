namespace Escarmouche.Core.Combat;

/// <param name="Capacite">Points à répartir à chaque tour entre les duels, en attaque ou en défense.</param>
/// <param name="Defense">Défense de base, valable contre toutes les attaques.</param>
public sealed record Combattant(string Nom, double Capacite, double Defense, Blessure Etat = Blessure.Aucune)
{
    public bool EstHorsDeCombat => Etat == Blessure.HorsDeCombat;

    public double CapaciteEffective(ReglesDuel regles) => Math.Max(0, Capacite - regles.Malus(Etat));

    public Combattant Subir(Blessure blessure) => this with { Etat = Etat.Aggraver(blessure) };
}
