namespace Escarmouche.Core.Combat;

/// <summary>Propose les ordres et exécute les tours d'un affrontement.</summary>
public sealed class MoteurAffrontement(ReglesDuel reglesDuel, ReglesDeplacement regles)
{
    private const double Tolerance = 1e-6;

    /// <summary>Un recul doit éloigner de chaque adversaire d'au moins cette part de sa longueur.</summary>
    private const double EloignementMinimal = 0.1;

    /// <summary>Angles d'approche autour d'une cible, du plus direct au plus écarté : 0, 5, -5, 10, -10…</summary>
    private static readonly double[] AnglesApproche =
        [0, .. Enumerable.Range(1, 18).SelectMany(i => new[] { 5.0 * i, -5.0 * i })];

    private readonly ResolveurDuel _duel = new(reglesDuel);

    /// <summary>Crée un affrontement ; les adversaires déjà à portée sont au contact.</summary>
    public EtatAffrontement Demarrer(Terrain terrain, IReadOnlyList<Pion> pions) =>
        new(terrain, pions, Contacts(pions, []));

    /// <summary>
    /// Rompre est impossible sans la place de reculer, ou quand aucune direction
    /// n'éloigne de tous les adversaires.
    /// </summary>
    public bool PeutRompre(EtatAffrontement etat, int pion) => Recul(etat, pion) is not null;

    /// <summary>Point le plus proche de la cible, dans sa direction, accessible en un tour.</summary>
    public Position LimiterDestination(EtatAffrontement etat, int pion, Position cible)
    {
        var depart = etat.Pions[pion].Position;
        var trajet = etat.Terrain.Borner(cible) - depart;
        return trajet.Longueur <= regles.DeplacementMax
            ? depart + trajet
            : depart + trajet * (regles.DeplacementMax / trajet.Longueur);
    }

    /// <summary>Ordres par défaut de tous les pions, dans l'ordre de leurs indices.</summary>
    public Ordre[] ProposerOrdres(EtatAffrontement etat)
    {
        var ordres = new Ordre[etat.Pions.Count];

        // Places occupées ou visées par les alliés, pour ne pas envoyer deux pions au même endroit.
        var places = Actifs(etat.Pions).Where(etat.EstAuContact)
            .Select(i => (etat.Pions[i].Camp, etat.Pions[i].Position)).ToList();

        for (var i = 0; i < ordres.Length; i++)
        {
            var pion = etat.Pions[i];
            if (!pion.EstActif || etat.EstTermine)
            {
                ordres[i] = new Ordre();
            }
            else if (etat.EstAuContact(i))
            {
                ordres[i] = ProposerDuels(etat, i);
            }
            else
            {
                var place = ChoisirPlace(etat, pion, places);
                places.Add((pion.Camp, place));
                ordres[i] = new Ordre { Destination = LimiterDestination(etat, i, place) };
            }
        }

        return ordres;
    }

    /// <summary>
    /// Indique si un ordre donné par le joueur vaut encore au tour suivant. Il cesse de valoir quand la
    /// situation du pion change : blessure, adversaires au contact différents ou destination atteinte.
    /// Rompre ne vaut que pour un tour.
    /// </summary>
    public static bool ResteValable(Ordre ordre, int pion, EtatAffrontement avant, EtatAffrontement apres)
    {
        if (ordre.Rompt || apres.EstTermine
            || avant.Pions[pion].Combattant.Etat != apres.Pions[pion].Combattant.Etat
            || !Adversaires(avant).SetEquals(Adversaires(apres)))
        {
            return false;
        }

        return apres.EstAuContact(pion)
            || ordre.Destination is not { } cible
            || apres.Pions[pion].Position.DistanceVers(apres.Terrain.Borner(cible)) > Tolerance;

        HashSet<int> Adversaires(EtatAffrontement etat) => [.. etat.DuelsDe(pion).Select(d => d.Adversaire(pion))];
    }

    public TourJoue Executer(EtatAffrontement etat, IReadOnlyList<Ordre> ordres, Random alea)
    {
        Verifier(etat, ordres);

        // Tous les duels se résolvent à partir de l'état de début de tour.
        var pions = etat.Pions.ToArray();
        var duels = new List<Duel>();
        var coups = new List<CoupPorte>();
        foreach (var duel in etat.Duels)
        {
            var resultat = _duel.Resoudre(
                duel.Jauge,
                Engager(etat, ordres[duel.Premier], duel.Premier, duel.Second),
                Engager(etat, ordres[duel.Second], duel.Second, duel.Premier),
                alea);
            duels.Add(duel with { Jauge = resultat.Jauge });

            if (resultat.Coup is { } coup)
            {
                var auteur = coup.Auteur == Cote.Premier ? duel.Premier : duel.Second;
                var cible = duel.Adversaire(auteur);
                pions[cible] = pions[cible] with { Combattant = pions[cible].Combattant.Subir(coup.Blessure) };
                coups.Add(new CoupPorte(auteur, cible, coup.Blessure));
            }
        }

        Deplacer(etat, ordres, pions);

        var contacts = Contacts(pions, duels);
        var apres = etat with { Pions = pions, Duels = contacts, Tour = etat.Tour + 1 };
        return new TourJoue(
            apres,
            coups,
            [.. contacts.Where(c => !duels.Any(d => MemePaire(c, d)))],
            [.. duels.Where(d => pions[d.Premier].EstActif && pions[d.Second].EstActif
                && !contacts.Any(c => MemePaire(c, d)))]);
    }

    private Ordre ProposerDuels(EtatAffrontement etat, int pion)
    {
        var duels = etat.DuelsDe(pion).ToArray();
        var affectations = OrdreParDefaut.Repartir(
            [.. duels.Select(d => d.Avantage(pion))],
            etat.Pions[pion].Combattant.CapaciteEffective(reglesDuel),
            reglesDuel);
        return new Ordre
        {
            Affectations = duels.Zip(affectations).ToDictionary(x => x.First.Adversaire(pion), x => x.Second),
        };
    }

    /// <summary>Place libre à portée de l'adversaire le plus proche, par le chemin le plus direct.</summary>
    private Position ChoisirPlace(EtatAffrontement etat, Pion pion, List<(Cote Camp, Position Position)> places)
    {
        var cible = etat.Pions.Where(p => p.EstActif && p.Camp != pion.Camp)
            .MinBy(p => p.Position.DistanceVers(pion.Position))!.Position;
        var approche = Direction(cible, pion.Position) * regles.Portee;
        var candidates = AnglesApproche.Select(angle => etat.Terrain.Borner(cible + Tourner(approche, angle))).ToArray();
        foreach (var candidate in candidates)
        {
            if (places.All(p => p.Camp != pion.Camp || p.Position.DistanceVers(candidate) >= regles.Espacement))
            {
                return candidate;
            }
        }

        return candidates[0];
    }

    private void Verifier(EtatAffrontement etat, IReadOnlyList<Ordre> ordres)
    {
        if (etat.EstTermine)
        {
            throw new InvalidOperationException("L'affrontement est terminé.");
        }

        if (ordres.Count != etat.Pions.Count)
        {
            throw new ArgumentException("Il faut un ordre par pion.", nameof(ordres));
        }

        foreach (var i in Actifs(etat.Pions).Where(etat.EstAuContact))
        {
            var combattant = etat.Pions[i].Combattant;
            if (ordres[i].Rompt)
            {
                if (!PeutRompre(etat, i))
                {
                    throw new InvalidOperationException($"{combattant.Nom} n'a pas la place de rompre.");
                }

                continue;
            }

            if (ordres[i].Affectations.Values.Any(a => a.Points < 0 || a.Manoeuvre == Manoeuvre.Rompre))
            {
                throw new InvalidOperationException($"Une affectation de {combattant.Nom} est invalide.");
            }

            if (ordres[i].PointsAffectes > combattant.CapaciteEffective(reglesDuel) + Tolerance)
            {
                throw new InvalidOperationException($"{combattant.Nom} dépasse sa capacité.");
            }
        }
    }

    private Engagement Engager(EtatAffrontement etat, Ordre ordre, int pion, int adversaire)
    {
        var combattant = etat.Pions[pion].Combattant;
        if (ordre.Rompt)
        {
            var points = combattant.CapaciteEffective(reglesDuel) / etat.DuelsDe(pion).Count();
            return new Engagement(Manoeuvre.Rompre, points, combattant.Defense);
        }

        var affectation = ordre.Affectations.GetValueOrDefault(adversaire);
        return new Engagement(affectation.Manoeuvre, affectation.Points, combattant.Defense);
    }

    /// <summary>Déplace simultanément les pions encore actifs.</summary>
    private void Deplacer(EtatAffrontement etat, IReadOnlyList<Ordre> ordres, Pion[] pions)
    {
        var trajets = new Position[pions.Length];
        foreach (var i in Actifs(pions))
        {
            trajets[i] = Trajet(etat, ordres, pions, i);
        }

        var fractions = FractionsParcourues(pions, trajets);

        // Les pions qui rompent passent en premier, puis les autres pions au contact.
        var ordrePassage = Actifs(pions).Where(i => trajets[i].Longueur > 0)
            .OrderBy(i => !etat.EstAuContact(i) ? 2 : ordres[i].Rompt ? 0 : 1).ToArray();
        Placer(pions, trajets, fractions, ordrePassage);
    }

    private Position Trajet(EtatAffrontement etat, IReadOnlyList<Ordre> ordres, Pion[] pions, int pion)
    {
        var ordre = ordres[pion];
        var depart = etat.Pions[pion].Position;
        var duels = etat.DuelsDe(pion).ToArray();
        if (duels.Length == 0)
        {
            return ordre.Destination is { } cible ? LimiterDestination(etat, pion, cible) - depart : default;
        }

        if (ordre.Rompt)
        {
            return Recul(etat, pion)!.Value;
        }

        if (duels.Length > 1 || !ordre.Suit)
        {
            return default;
        }

        var adversaire = duels[0].Adversaire(pion);
        return pions[adversaire].EstActif
            && ordres[adversaire].Rompt
            && Engager(etat, ordre, pion, adversaire).Attaque
            ? etat.Terrain.Borner(depart + Recul(etat, adversaire)!.Value) - depart
            : default;
    }

    /// <summary>
    /// Part de son trajet que chaque pion parcourt avant d'arriver à portée d'un adversaire.
    /// Les contacts sont traités dans l'ordre où ils se produisent.
    /// </summary>
    private double[] FractionsParcourues(Pion[] pions, Position[] trajets)
    {
        var fractions = new double[pions.Length];
        var enMouvement = trajets.Select(t => t.Longueur > 0).ToArray();
        var instant = 0.0;

        Position Vitesse(int i) => enMouvement[i] ? trajets[i] : default;
        Position Actuelle(int i) => pions[i].Position + trajets[i] * (enMouvement[i] ? instant : fractions[i]);

        while (true)
        {
            (double Delai, int Premier, int Second)? prochain = null;
            foreach (var (premier, second) in Paires(pions))
            {
                var delai = DelaiAvantContact(
                    Actuelle(second) - Actuelle(premier), Vitesse(second) - Vitesse(premier));
                if (delai <= 1 - instant && (prochain is null || delai < prochain.Value.Delai))
                {
                    prochain = (delai.Value, premier, second);
                }
            }

            if (prochain is not { } contact)
            {
                break;
            }

            instant += contact.Delai;
            Arreter(contact.Premier);
            Arreter(contact.Second);
        }

        for (var i = 0; i < pions.Length; i++)
        {
            if (enMouvement[i])
            {
                fractions[i] = 1;
            }
        }

        return fractions;

        void Arreter(int i)
        {
            if (enMouvement[i])
            {
                fractions[i] = instant;
                enMouvement[i] = false;
            }
        }
    }

    /// <summary>
    /// Avance chaque pion le plus loin possible sans finir sur un allié. Deux passes,
    /// pour profiter de la place libérée par ceux qui sont partis entre-temps.
    /// </summary>
    private void Placer(Pion[] pions, Position[] trajets, double[] fractions, int[] ordrePassage)
    {
        const int Etapes = 20;
        var departs = pions.Select(p => p.Position).ToArray();
        var atteintes = new int[pions.Length];

        for (var passe = 0; passe < 2; passe++)
        {
            foreach (var i in ordrePassage)
            {
                for (var etape = Etapes; etape > atteintes[i]; etape--)
                {
                    var position = departs[i] + trajets[i] * (fractions[i] * etape / Etapes);
                    if (EstLibre(pions, i, position))
                    {
                        pions[i] = pions[i] with { Position = position };
                        atteintes[i] = etape;
                        break;
                    }
                }
            }
        }
    }

    private bool EstLibre(IReadOnlyList<Pion> pions, int pion, Position position) =>
        Actifs(pions).All(j => j == pion
            || pions[j].Camp != pions[pion].Camp
            || pions[j].Position.DistanceVers(position) >= regles.Espacement - Tolerance);

    /// <summary>Déplacement d'un pion qui rompt, à l'opposé de ses adversaires, ou <c>null</c> s'il est bloqué.</summary>
    private Position? Recul(EtatAffrontement etat, int pion)
    {
        var position = etat.Pions[pion].Position;
        var directions = etat.DuelsDe(pion)
            .Select(d => Direction(etat.Pions[d.Adversaire(pion)].Position, position)).ToArray();
        var somme = directions.Aggregate(default(Position), (a, b) => a + b);
        if (somme.Longueur < Tolerance)
        {
            return null;
        }

        var direction = somme * (1 / somme.Longueur);
        if (directions.Any(d => d.X * direction.X + d.Y * direction.Y < EloignementMinimal))
        {
            return null;
        }

        var recul = direction * regles.Recul;
        return etat.Terrain.Contient(position + recul) && EstLibre(etat.Pions, pion, position + recul) ? recul : null;
    }

    /// <summary>Adversaires à portée. Les duels déjà en cours conservent leur jauge.</summary>
    private Duel[] Contacts(IReadOnlyList<Pion> pions, IReadOnlyList<Duel> enCours) =>
    [
        .. Paires(pions)
            .Where(p => pions[p.Premier].Position.DistanceVers(pions[p.Second].Position) <= regles.Portee + Tolerance)
            .Select(p => new Duel(p.Premier, p.Second))
            .Select(d => enCours.FirstOrDefault(e => MemePaire(d, e)) ?? d),
    ];

    /// <summary>
    /// Délai avant que deux pions en mouvement arrivent à portée,
    /// ou <c>null</c> si leurs trajets ne se rejoignent pas.
    /// </summary>
    private double? DelaiAvantContact(Position ecart, Position vitesse)
    {
        // Première solution de |ecart + vitesse × t| = portée.
        var a = vitesse.X * vitesse.X + vitesse.Y * vitesse.Y;
        var b = 2 * (ecart.X * vitesse.X + ecart.Y * vitesse.Y);
        var c = ecart.X * ecart.X + ecart.Y * ecart.Y - regles.Portee * regles.Portee;
        var discriminant = b * b - 4 * a * c;
        if (a < 1e-12 || b >= 0 || discriminant < 0)
        {
            return null;
        }

        return Math.Max(0, (-b - Math.Sqrt(discriminant)) / (2 * a));
    }

    private static bool MemePaire(Duel a, Duel b) => a.Premier == b.Premier && a.Second == b.Second;

    private static IEnumerable<int> Actifs(IReadOnlyList<Pion> pions) =>
        Enumerable.Range(0, pions.Count).Where(i => pions[i].EstActif);

    private static IEnumerable<(int Premier, int Second)> Paires(IReadOnlyList<Pion> pions) =>
        from premier in Actifs(pions)
        where pions[premier].Camp == Cote.Premier
        from second in Actifs(pions)
        where pions[second].Camp == Cote.Second
        select (premier, second);

    private static Position Direction(Position depuis, Position vers)
    {
        var ecart = vers - depuis;
        return ecart.Longueur == 0 ? default : ecart * (1 / ecart.Longueur);
    }

    private static Position Tourner(Position vecteur, double degres)
    {
        var (sin, cos) = Math.SinCos(degres * Math.PI / 180);
        return new Position(vecteur.X * cos - vecteur.Y * sin, vecteur.X * sin + vecteur.Y * cos);
    }
}
