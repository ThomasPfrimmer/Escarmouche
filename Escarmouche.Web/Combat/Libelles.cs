using Escarmouche.Core.Combat;

namespace Escarmouche.Web.Combat;

public static class Libelles
{
    public static string Nom(Manoeuvre manoeuvre) => manoeuvre switch
    {
        Manoeuvre.Attaquer => "Attaquer",
        Manoeuvre.Parer => "Parer",
        Manoeuvre.Rompre => "Rompre",
        _ => "Contre-attaquer",
    };

    public static string Description(Manoeuvre manoeuvre) => manoeuvre switch
    {
        Manoeuvre.Attaquer => "Cherche à gagner l'avantage.",
        Manoeuvre.Parer => "Réduit l'avantage adverse, sans pouvoir en gagner.",
        Manoeuvre.Rompre => "Réduit fortement l'avantage adverse, mais recule.",
        _ => "Renverse l'avantage adverse, ou l'aggrave en cas d'échec.",
    };

    public static string Etat(Blessure etat) => etat switch
    {
        Blessure.Aucune => "Indemne",
        Blessure.Legere => "Blessure légère",
        Blessure.Grave => "Blessure grave",
        _ => "Hors de combat",
    };

    /// <summary>Résume un tour pour le journal, une phrase par événement.</summary>
    public static IReadOnlyList<string> Decrire(EtatAffrontement avant, IReadOnlyList<Ordre> ordres, TourJoue tour)
    {
        var phrases = new List<string>();
        foreach (var duel in avant.Duels)
        {
            phrases.Add($"{Action(duel.Premier, duel.Second)} – {Action(duel.Second, duel.Premier)}.");
        }

        foreach (var coup in tour.Coups)
        {
            phrases.Add(coup.Blessure == Blessure.Aucune
                ? $"{Nom(coup.Auteur)} porte un coup à {Nom(coup.Cible)}, sans le blesser."
                : $"{Nom(coup.Auteur)} porte un coup ! {Nom(coup.Cible)} : {Etat(tour.Etat.Pions[coup.Cible].Combattant.Etat).ToLowerInvariant()}.");
        }

        phrases.AddRange(tour.ContactsEtablis.Select(d => $"{Nom(d.Premier)} et {Nom(d.Second)} engagent le combat."));
        phrases.AddRange(tour.ContactsRompus.Select(d => $"{Nom(d.Premier)} et {Nom(d.Second)} se séparent."));
        return phrases.Count > 0 ? phrases : ["Déplacements."];

        string Nom(int pion) => avant.Pions[pion].Combattant.Nom;

        string Action(int pion, int adversaire)
        {
            if (ordres[pion].Rompt)
            {
                return $"{Nom(pion)} rompt";
            }

            var affectation = ordres[pion].Affectations.GetValueOrDefault(adversaire);
            return affectation.Points > 0
                ? $"{Nom(pion)} : {Libelles.Nom(affectation.Manoeuvre).ToLowerInvariant()} ({affectation.Points})"
                : $"{Nom(pion)} : garde seule";
        }
    }
}
