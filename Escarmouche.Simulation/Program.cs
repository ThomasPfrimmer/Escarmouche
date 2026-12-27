using System.Diagnostics;
using System.Text;
using Escarmouche.Core.Combat;
using Choix = System.Func<Escarmouche.Core.Combat.EtatAffrontement, int, Escarmouche.Core.Combat.Ordre, Escarmouche.Core.Combat.Ordre>;

// Simule des affrontements pour régler ReglesDuel et ReglesDeplacement.
// Usage : dotnet run --project Escarmouche.Simulation [-- <combats par ligne> [Regle=valeur ...]]
// Exemple : dotnet run -c Release --project Escarmouche.Simulation -- 5000 Seuil=4.5 BonusRompre=1

const int ToursMax = 300;
const double Capacite = 5;
const double Defense = 3;

Console.OutputEncoding = Encoding.UTF8;
var chrono = Stopwatch.StartNew();
var nombre = args.Length > 0 ? int.Parse(args[0]) : 5_000;
var regles = new ReglesDuel();
foreach (var reglage in args.Skip(1))
{
    var morceaux = reglage.Split('=');
    var propriete = typeof(ReglesDuel).GetProperty(morceaux[0])
        ?? throw new ArgumentException($"Règle inconnue : {morceaux[0]}");
    propriete.SetValue(regles, double.Parse(morceaux[1], System.Globalization.CultureInfo.InvariantCulture));
}

var moteur = new MoteurAffrontement(regles, ReglesDeplacement.ParDefaut);

Choix parDefaut = (_, _, ordre) => ordre;
var strategies = new (string Nom, Choix Choisir)[]
{
    ("Attaque", (etat, i, ordre) => EnDuel(etat, i, ordre, _ => Manoeuvre.Attaquer)),
    ("Défaut", parDefaut),
    ("Rompt", (etat, i, ordre) => EnDifficulte(etat, i) && moteur.PeutRompre(etat, i) ? new Ordre { Rompt = true } : ordre),
    ("Contre", (etat, i, ordre) => EnDuel(etat, i, ordre,
        avantage => avantage <= -regles.Seuil / 2 ? Manoeuvre.ContreAttaquer : Manoeuvre.Attaquer)),
};

Console.WriteLine($"{nombre} combats par ligne, capacité {Capacite}, défense de base {Defense}");
Console.WriteLine();
Console.WriteLine("Un contre un, ordres par défaut, selon l'écart de capacité");
Console.WriteLine("Écart | Victoires | Tours | Victoire si 1re blessure infligée");
foreach (var (ecart, bilan) in EnParallele(new[] { 0, 0.5, 1, 2, 3 }, e => Simuler(1, 1, Capacite + e, parDefaut, parDefaut)))
{
    Console.WriteLine($"{ecart,5} | {bilan.Victoires,9:P1} | {bilan.Tours,5:F1} | {bilan.VictoiresApresPremiereBlessure:P1}");
}

Console.WriteLine();
Console.WriteLine("Un contre un, victoires de la ligne contre la colonne");
Console.WriteLine($"{"",-9}{string.Concat(strategies.Select(s => $"{s.Nom,10}"))}");
foreach (var ligne in strategies)
{
    var bilans = EnParallele(strategies, colonne => Simuler(1, 1, Capacite, ligne.Choisir, colonne.Choisir));
    Console.WriteLine($"{ligne.Nom,-9}{string.Concat(bilans.Select(b => $"{b.Resultat.Victoires,10:P1}"))}");
}

// Répartitions possibles pour un camp en infériorité ; en face, ordres par défaut.
var repartitions = new (string Nom, Choix Choisir)[]
{
    ("Défaut", parDefaut),
    ("Attaque partagée", (etat, i, ordre) => EnDuel(etat, i, ordre, _ => Manoeuvre.Attaquer)),
    ("Tout sur une cible", ToutSurUneCible),
    ("Pare tout", (etat, i, ordre) => EnDuel(etat, i, ordre, _ => Manoeuvre.Parer)),
    ("Rompt à plusieurs", (etat, i, ordre) =>
        etat.DuelsDe(i).Count() > 1 && moteur.PeutRompre(etat, i) ? new Ordre { Rompt = true } : ordre),
};

Console.WriteLine();
Console.WriteLine("Camp en infériorité : victoires (durée en tours), selon sa stratégie");
Console.WriteLine($"{"",-20}{"1 contre 2",16}{"1 contre 3",16}{"2 contre 3",16}{"8 contre 5+5",16}{"11 contre 5+5",16}");
foreach (var (nom, choisir) in repartitions)
{
    var cas = new (int Un, int Autre, double Capacite)[] { (1, 2, 5), (1, 3, 5), (2, 3, 5), (1, 2, 8), (1, 2, 11) };
    var bilans = EnParallele(cas, c => Simuler(c.Un, c.Autre, c.Capacite, choisir, parDefaut));
    Console.WriteLine($"{nom,-20}{string.Concat(bilans.Select(b => $"{$"{b.Resultat.Victoires:P1} ({b.Resultat.Tours:F0})",16}"))}");
}

Console.WriteLine();
Console.WriteLine($"Durée de la simulation : {chrono.Elapsed.TotalSeconds:F1} s");

bool EnDifficulte(EtatAffrontement etat, int i) => etat.DuelsDe(i).Any(d => d.Avantage(i) <= -regles.Seuil / 2);

// Garde le partage des points par défaut, mais change les manœuvres.
Ordre EnDuel(EtatAffrontement etat, int i, Ordre ordre, Func<double, Manoeuvre> choisir) => ordre with
{
    Affectations = etat.DuelsDe(i).ToDictionary(
        d => d.Adversaire(i),
        d => ordre.Affectations[d.Adversaire(i)] with { Manoeuvre = choisir(d.Avantage(i)) }),
};

Ordre ToutSurUneCible(EtatAffrontement etat, int i, Ordre ordre)
{
    var cible = etat.DuelsDe(i).MaxBy(d => d.Avantage(i));
    return cible is null
        ? ordre
        : new Ordre().Affecter(
            cible.Adversaire(i), new Affectation(Manoeuvre.Attaquer, etat.Pions[i].Combattant.CapaciteEffective(regles)));
}

static List<(T Cas, Bilan Resultat)> EnParallele<T>(IEnumerable<T> cas, Func<T, Bilan> simuler) =>
    [.. cas.AsParallel().AsOrdered().Select(c => (c, simuler(c)))];

Bilan Simuler(int premiers, int seconds, double capacitePremiers, Choix choixPremiers, Choix choixSeconds)
{
    var alea = new Random(12345);
    int victoires = 0, blesses = 0, blessesGagnants = 0;
    long tours = 0;
    Pion[] pions =
    [
        .. Enumerable.Range(0, premiers).Select(i => Placer(Cote.Premier, 8, i, premiers, capacitePremiers)),
        .. Enumerable.Range(0, seconds).Select(i => Placer(Cote.Second, 12, i, seconds, Capacite)),
    ];

    for (var n = 0; n < nombre; n++)
    {
        var etat = moteur.Demarrer(new Terrain(20, 12), pions);
        Cote? premiereBlessure = null;
        while (!etat.EstTermine && etat.Tour < ToursMax)
        {
            var ordres = moteur.ProposerOrdres(etat);
            for (var i = 0; i < ordres.Length; i++)
            {
                if (etat.EstAuContact(i))
                {
                    var choix = etat.Pions[i].Camp == Cote.Premier ? choixPremiers : choixSeconds;
                    ordres[i] = choix(etat, i, ordres[i]);
                }
            }

            var tour = moteur.Executer(etat, ordres, alea);
            if (premiereBlessure is null && tour.Coups.FirstOrDefault(c => c.Blessure != Blessure.Aucune) is { } coup)
            {
                premiereBlessure = etat.Pions[coup.Auteur].Camp;
            }

            etat = tour.Etat;
        }

        tours += etat.Tour;
        var gagne = etat.Vainqueur == Cote.Premier;
        victoires += gagne ? 1 : 0;
        if (premiereBlessure == Cote.Premier)
        {
            blesses++;
            blessesGagnants += gagne ? 1 : 0;
        }
    }

    return new Bilan(
        (double)victoires / nombre, (double)tours / nombre, (double)blessesGagnants / Math.Max(1, blesses));
}

static Pion Placer(Cote camp, double x, int rang, int effectif, double capacite) => new(
    new Combattant($"{camp} {rang}", capacite, Defense),
    new Position(x, 6 + 1.5 * (rang - (effectif - 1) / 2.0)),
    camp);

internal sealed record Bilan(double Victoires, double Tours, double VictoiresApresPremiereBlessure);
