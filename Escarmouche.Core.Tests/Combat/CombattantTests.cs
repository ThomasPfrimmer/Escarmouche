using Escarmouche.Core.Combat;

namespace Escarmouche.Core.Tests.Combat;

public class CombattantTests
{
    [Theory]
    [InlineData(Blessure.Aucune, Blessure.Legere, Blessure.Legere)]
    [InlineData(Blessure.Legere, Blessure.Aucune, Blessure.Legere)]
    [InlineData(Blessure.Legere, Blessure.Legere, Blessure.Grave)]
    [InlineData(Blessure.Grave, Blessure.Legere, Blessure.HorsDeCombat)]
    [InlineData(Blessure.Legere, Blessure.HorsDeCombat, Blessure.HorsDeCombat)]
    [InlineData(Blessure.HorsDeCombat, Blessure.Legere, Blessure.HorsDeCombat)]
    public void Les_blessures_s_aggravent(Blessure etat, Blessure nouvelle, Blessure attendue)
    {
        Assert.Equal(attendue, new Combattant("Test", 5, 3, etat).Subir(nouvelle).Etat);
    }

    [Fact]
    public void Une_blessure_reduit_la_capacite()
    {
        var regles = new ReglesDuel { MalusBlessureGrave = 2 };

        Assert.Equal(3, new Combattant("Test", 5, 3, Blessure.Grave).CapaciteEffective(regles));
    }

    [Theory]
    [InlineData(0, Manoeuvre.Attaquer)]
    [InlineData(-2, Manoeuvre.Attaquer)]
    [InlineData(-2.5, Manoeuvre.Parer)]
    public void L_ordre_par_defaut_pare_en_difficulte(double avantage, Manoeuvre attendue)
    {
        Assert.Equal(attendue, OrdreParDefaut.Proposer(avantage, new ReglesDuel { Seuil = 5 }));
    }
}
