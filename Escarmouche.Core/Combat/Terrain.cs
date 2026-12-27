namespace Escarmouche.Core.Combat;

/// <summary>Position ou déplacement sur le terrain, en mètres.</summary>
public readonly record struct Position(double X, double Y)
{
    public double Longueur => Math.Sqrt(X * X + Y * Y);

    public double DistanceVers(Position autre) => (autre - this).Longueur;

    public static Position operator +(Position a, Position b) => new(a.X + b.X, a.Y + b.Y);

    public static Position operator -(Position a, Position b) => new(a.X - b.X, a.Y - b.Y);

    public static Position operator *(Position a, double facteur) => new(a.X * facteur, a.Y * facteur);
}

/// <summary>Terrain rectangulaire sans obstacle, en mètres.</summary>
public sealed record Terrain(double Largeur, double Hauteur)
{
    /// <summary>Distance minimale entre le centre d'un combattant et le bord.</summary>
    public const double Marge = 0.5;

    public bool Contient(Position position) => Borner(position) == position;

    public Position Borner(Position position) => new(
        Math.Clamp(position.X, Marge, Largeur - Marge),
        Math.Clamp(position.Y, Marge, Hauteur - Marge));
}
