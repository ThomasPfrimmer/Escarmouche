using System.Globalization;
using Escarmouche.Core.Combat;

namespace Escarmouche.Web.Combat;

/// <summary>Flèche d'attaque dessinée sur le terrain, en mètres.</summary>
/// <param name="Contour">Sommets du polygone, au format de l'attribut SVG <c>points</c>.</param>
public sealed record Fleche(int Auteur, int Cible, double Points, string Contour)
{
    public const double RayonPion = 0.35;

    /// <summary>Épaisseur du trait pour chaque point investi dans l'attaque.</summary>
    private const double EpaisseurParPoint = 0.05;

    /// <summary>Une flèche par attaque prévue. Deux attaques réciproques se rencontrent à mi-chemin.</summary>
    public static IEnumerable<Fleche> Tracer(EtatAffrontement etat, IReadOnlyList<Ordre> ordres)
    {
        foreach (var duel in etat.Duels)
        {
            var premier = ordres[duel.Premier].PointsAttaque(duel.Second);
            var second = ordres[duel.Second].PointsAttaque(duel.Premier);
            var reciproque = premier > 0 && second > 0;
            if (premier > 0)
            {
                yield return Creer(etat, duel.Premier, duel.Second, premier, reciproque);
            }

            if (second > 0)
            {
                yield return Creer(etat, duel.Second, duel.Premier, second, reciproque);
            }
        }
    }

    private static Fleche Creer(EtatAffrontement etat, int auteur, int cible, double points, bool reciproque)
    {
        var centre = etat.Pions[auteur].Position;
        var ecart = etat.Pions[cible].Position - centre;
        var distance = ecart.Longueur;
        var axe = distance > 0 ? ecart * (1 / distance) : new Position(1, 0);
        var normale = new Position(-axe.Y, axe.X);

        // La flèche part du bord du pion et s'arrête au bord de la cible, ou à mi-chemin.
        var fin = Math.Max(RayonPion, reciproque ? distance / 2 : distance - RayonPion);
        var epaisseur = points * EpaisseurParPoint;
        var pointe = Math.Min(epaisseur + 0.1, (fin - RayonPion) * 0.6);
        var talon = fin - pointe;
        var demiTrait = epaisseur / 2;
        var demiPointe = demiTrait + 0.1;

        Position[] sommets =
        [
            Point(RayonPion, demiTrait), Point(talon, demiTrait), Point(talon, demiPointe),
            Point(fin, 0),
            Point(talon, -demiPointe), Point(talon, -demiTrait), Point(RayonPion, -demiTrait),
        ];
        return new Fleche(auteur, cible, points, string.Join(' ', sommets.Select(
            s => string.Create(CultureInfo.InvariantCulture, $"{s.X:0.###},{s.Y:0.###}"))));

        Position Point(double avance, double cote) => centre + axe * avance + normale * cote;
    }
}
