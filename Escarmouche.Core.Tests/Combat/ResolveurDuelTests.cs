using Escarmouche.Core.Combat;

namespace Escarmouche.Core.Tests.Combat;

public class ResolveurDuelTests
{
    private const double SansBlessure = 0.99;

    // Règles figées, pour que l'équilibrage ne casse pas les tests.
    private static readonly ReglesDuel Regles = new()
    {
        Seuil = 5,
        PoidsCapacite = 1,
        AmplitudeHasard = 6,
        BonusParer = 2,
        BonusRompre = 4,
        MalusContreAttaque = 1,
        AggravationContreAttaque = 1.5,
        Recuperation = 2,
        ProbabiliteLegere = 0.40,
        ProbabiliteGrave = 0.25,
        ProbabiliteHorsDeCombat = 0.10,
    };

    private readonly ResolveurDuel _resolveur = new(Regles);

    private ResultatTour Resoudre(
        double jauge,
        (double Points, Manoeuvre Manoeuvre) premier,
        (double Points, Manoeuvre Manoeuvre) second,
        double hasard = 0,
        double blessure = SansBlessure) =>
        _resolveur.Resoudre(
            jauge,
            new Engagement(premier.Manoeuvre, premier.Points, Defense: 0),
            new Engagement(second.Manoeuvre, second.Points, Defense: 0),
            new AleaFixe(hasard, blessure));

    [Fact]
    public void Deux_attaques_deplacent_la_jauge_de_l_ecart_de_capacite()
    {
        var resultat = Resoudre(1, (7, Manoeuvre.Attaquer), (5, Manoeuvre.Attaquer));

        Assert.Equal(3, resultat.Jauge);
        Assert.Null(resultat.Coup);
    }

    [Fact]
    public void Le_hasard_peut_compenser_l_ecart_de_capacite()
    {
        var resultat = Resoudre(0, (7, Manoeuvre.Attaquer), (5, Manoeuvre.Attaquer), hasard: -4);

        Assert.Equal(-2, resultat.Jauge, 6);
    }

    [Theory]
    [InlineData(4, 7, 5, Cote.Premier)]
    [InlineData(-4, 5, 7, Cote.Second)]
    public void Au_seuil_le_coup_porte_et_la_jauge_revient_a_zero(
        double jauge, double premier, double second, Cote auteur)
    {
        var resultat = Resoudre(jauge, (premier, Manoeuvre.Attaquer), (second, Manoeuvre.Attaquer));

        Assert.Equal(new Coup(auteur, Blessure.Aucune), resultat.Coup);
        Assert.Equal(0, resultat.Jauge);
    }

    [Theory]
    [InlineData(0.05, Blessure.HorsDeCombat)]
    [InlineData(0.20, Blessure.Grave)]
    [InlineData(0.50, Blessure.Legere)]
    [InlineData(0.90, Blessure.Aucune)]
    public void La_blessure_depend_d_un_tirage_separe(double tirage, Blessure attendue)
    {
        var resultat = Resoudre(4, (7, Manoeuvre.Attaquer), (5, Manoeuvre.Attaquer), blessure: tirage);

        Assert.Equal(attendue, resultat.Coup?.Blessure);
    }

    [Fact]
    public void Parer_reduit_l_avantage_adverse()
    {
        var resultat = Resoudre(3, (5, Manoeuvre.Attaquer), (5, Manoeuvre.Parer));

        Assert.Equal(1, resultat.Jauge);
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(-1, -1)]
    public void Parer_ne_fait_pas_gagner_d_avantage(double jauge, double attendue)
    {
        var resultat = Resoudre(jauge, (5, Manoeuvre.Attaquer), (5, Manoeuvre.Parer), hasard: -5);

        Assert.Equal(attendue, resultat.Jauge);
    }

    [Fact]
    public void Rompre_reduit_plus_que_parer()
    {
        var resultat = Resoudre(4.5, (5, Manoeuvre.Attaquer), (5, Manoeuvre.Rompre));

        Assert.Equal(0.5, resultat.Jauge);
    }

    [Theory]
    [InlineData(Manoeuvre.Parer, 4, 0)]
    [InlineData(Manoeuvre.Parer, 0, 2)]
    [InlineData(Manoeuvre.Attaquer, 0, 2)]
    [InlineData(Manoeuvre.ContreAttaquer, 0, 2)]
    public void La_defense_de_base_s_applique_et_les_points_de_defense_s_y_ajoutent(
        Manoeuvre manoeuvre, double points, double attendue)
    {
        // Attaque de 5 contre 3 en défense de base ; parer ajoute ses points et son bonus.
        var tour = _resolveur.Resoudre(
            0, new Engagement(Manoeuvre.Attaquer, 5, 3), new Engagement(manoeuvre, points, 3), new AleaFixe(0, SansBlessure));

        Assert.Equal(attendue, tour.Jauge);
    }

    [Fact]
    public void Sans_point_on_ne_gagne_pas_d_avantage()
    {
        var resultat = Resoudre(0, (5, Manoeuvre.Attaquer), (0, Manoeuvre.Attaquer), hasard: -5.9);

        Assert.Equal(0, resultat.Jauge);
    }

    [Fact]
    public void Une_attaque_faible_decouvre_celui_qui_la_porte()
    {
        var tour = _resolveur.Resoudre(
            0, new Engagement(Manoeuvre.Attaquer, 5, 3), new Engagement(Manoeuvre.Attaquer, 1, 3), new AleaFixe(0, SansBlessure));

        Assert.Equal(4, tour.Jauge);
    }

    [Fact]
    public void Contre_attaque_reussie_renverse_l_avantage()
    {
        // Marge de l'attaquant : +1 (malus de la contre-attaque) - 2 = -1.
        var resultat = Resoudre(3, (5, Manoeuvre.Attaquer), (5, Manoeuvre.ContreAttaquer), hasard: -2);

        Assert.Equal(-4, resultat.Jauge, 6);
    }

    [Fact]
    public void Contre_attaque_ratee_aggrave_l_avantage_adverse()
    {
        // Marge de l'attaquant : +1 (malus de la contre-attaque) + 1 = 2, multipliée par 1,5.
        var resultat = Resoudre(1, (5, Manoeuvre.Attaquer), (5, Manoeuvre.ContreAttaquer), hasard: 1);

        Assert.Equal(4, resultat.Jauge, 6);
    }

    [Theory]
    [InlineData(3, Manoeuvre.Parer, Manoeuvre.Parer, 1)]
    [InlineData(-3, Manoeuvre.Parer, Manoeuvre.Parer, -1)]
    [InlineData(1, Manoeuvre.Parer, Manoeuvre.Rompre, 0)]
    [InlineData(3, Manoeuvre.Parer, Manoeuvre.ContreAttaquer, 3)]
    public void Sans_attaque_seul_un_defenseur_en_difficulte_se_retablit(
        double jauge, Manoeuvre premier, Manoeuvre second, double attendue)
    {
        var resultat = Resoudre(jauge, (5, premier), (5, second));

        Assert.Equal(attendue, resultat.Jauge);
        Assert.Null(resultat.Coup);
    }

    [Fact]
    public void Inverser_les_combattants_inverse_le_resultat()
    {
        foreach (var a in Enum.GetValues<Manoeuvre>())
        {
            foreach (var b in Enum.GetValues<Manoeuvre>())
            {
                foreach (var jauge in new[] { -3.0, 0, 3 })
                {
                    var direct = Resoudre(jauge, (6, a), (5, b), hasard: 1.5);
                    var inverse = Resoudre(-jauge, (5, b), (6, a), hasard: a == Manoeuvre.Attaquer && b == Manoeuvre.Attaquer ? -1.5 : 1.5);

                    Assert.Equal(direct.Jauge, -inverse.Jauge, 6);
                    Assert.Equal(direct.Coup is null, inverse.Coup is null);
                    if (direct.Coup is not null)
                    {
                        Assert.NotEqual(direct.Coup.Auteur, inverse.Coup!.Auteur);
                    }
                }
            }
        }
    }

    [Fact]
    public void Une_meme_graine_rejoue_le_meme_duel()
    {
        Assert.Equal(Jouer(42), Jouer(42));

        List<ResultatTour> Jouer(int graine)
        {
            var alea = new Random(graine);
            var tours = new List<ResultatTour>();
            var jauge = 0.0;
            for (var i = 0; i < 50; i++)
            {
                var tour = _resolveur.Resoudre(
                    jauge, new Engagement(Manoeuvre.Attaquer, 5, 3), new Engagement(Manoeuvre.Attaquer, 5, 3), alea);
                jauge = tour.Jauge;
                tours.Add(tour);
            }

            return tours;
        }
    }

    /// <summary>Hasard choisi par le test, en points d'avantage, puis tirage de blessure.</summary>
    private sealed class AleaFixe(double hasard, double blessure) : Random
    {
        private readonly Queue<double> _tirages = new(
            [0.5 + hasard / Regles.AmplitudeHasard / 2, 0.5 - hasard / Regles.AmplitudeHasard / 2, blessure]);

        public override double NextDouble() => _tirages.Dequeue();
    }
}
