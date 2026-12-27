using Escarmouche.Core.Combat;

namespace Escarmouche.Core.Tests.Combat;

public class OrdreParDefautTests
{
    private static readonly ReglesDuel Regles = new() { Seuil = 4 };

    [Fact]
    public void Seul_contre_un_tous_les_points_vont_au_duel()
    {
        Assert.Equal([new Affectation(Manoeuvre.Attaquer, 5)], OrdreParDefaut.Repartir([0], 5, Regles));
    }

    [Fact]
    public void Contre_plusieurs_on_attaque_celui_qu_on_domine_et_on_pare_les_autres()
    {
        var affectations = OrdreParDefaut.Repartir([-1, 1], 5, Regles);

        Assert.Equal([Manoeuvre.Parer, Manoeuvre.Attaquer], affectations.Select(a => a.Manoeuvre));
        Assert.Equal(5, affectations.Sum(a => a.Points));
    }

    [Theory]
    [InlineData(5, 2, new[] { 2.5, 2.5 })]
    [InlineData(4.5, 2, new[] { 2.5, 2 })]
    [InlineData(5, 3, new[] { 2, 1.5, 1.5 })]
    [InlineData(0, 2, new[] { 0.0, 0 })]
    public void Le_partage_est_equitable(double capacite, int parts, double[] attendu)
    {
        Assert.Equal(attendu, OrdreParDefaut.Partager(capacite, parts));
    }
}
