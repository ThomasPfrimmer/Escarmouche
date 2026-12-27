using Escarmouche.Core.Combat;

namespace Escarmouche.Core.Tests.Combat;

public class MoteurAffrontementTests
{
    private const Cote A = Cote.Premier;
    private const Cote B = Cote.Second;

    private static readonly ReglesDeplacement Deplacement = new()
    {
        DeplacementMax = 3,
        Portee = 1.5,
        Recul = 1.5,
        Espacement = 0.9,
    };

    // Sans hasard dans la jauge ; un coup porté met toujours hors de combat.
    private static readonly ReglesDuel Duel = new()
    {
        Seuil = 5,
        PoidsCapacite = 1,
        AmplitudeHasard = 0,
        BonusParer = 2,
        BonusRompre = 4,
        ProbabiliteHorsDeCombat = 1,
    };

    private readonly MoteurAffrontement _moteur = new(Duel, Deplacement);

    /// <summary>Combattants de capacité 5 et sans défense de base, sauf indication contraire.</summary>
    private static Pion Pion(Cote camp, double x, double y, double capacite = 5, double defense = 0) =>
        new(new Combattant($"{camp} {x}", capacite, defense), new Position(x, y), camp);

    private EtatAffrontement Etat(params Pion[] pions) => _moteur.Demarrer(new Terrain(20, 12), pions);

    private static EtatAffrontement AvecJauge(EtatAffrontement etat, double jauge) =>
        etat with { Duels = [.. etat.Duels.Select(d => d with { Jauge = jauge })] };

    private TourJoue Executer(EtatAffrontement etat, params Ordre[] ordres) =>
        _moteur.Executer(etat, ordres, new Random(1));

    private static Ordre AllerVers(double x, double y) => new() { Destination = new Position(x, y) };

    private static Ordre Contre(int adversaire, Manoeuvre manoeuvre, double points = 5) =>
        new Ordre().Affecter(adversaire, new Affectation(manoeuvre, points));

    private static readonly Ordre Attendre = new();
    private static readonly Ordre Rompre = new() { Rompt = true };

    [Fact]
    public void Un_deplacement_est_limite_par_tour()
    {
        var tour = Executer(Etat(Pion(A, 2, 6), Pion(B, 18, 6)), AllerVers(10, 6), Attendre);

        Assert.Equal(new Position(5, 6), tour.Etat.Pions[0].Position);
        Assert.Equal(new Position(18, 6), tour.Etat.Pions[1].Position);
        Assert.Equal(1, tour.Etat.Tour);
    }

    [Fact]
    public void Une_destination_reste_dans_le_terrain()
    {
        var destination = _moteur.LimiterDestination(Etat(Pion(A, 2, 6), Pion(B, 18, 6)), 0, new(-5, 6));

        Assert.Equal(new Position(0.5, 6), destination);
    }

    [Fact]
    public void Deux_adversaires_qui_se_rejoignent_s_arretent_au_contact()
    {
        var tour = Executer(Etat(Pion(A, 8, 6), Pion(B, 12, 6)), AllerVers(11, 6), AllerVers(9, 6));

        Assert.Single(tour.ContactsEtablis);
        Assert.Equal(9.25, tour.Etat.Pions[0].Position.X, 6);
        Assert.Equal(10.75, tour.Etat.Pions[1].Position.X, 6);
    }

    [Fact]
    public void Deux_trajets_qui_se_croisent_provoquent_une_interception()
    {
        // Les points d'arrivée sont hors de portée, mais les trajets se croisent.
        var tour = Executer(Etat(Pion(A, 8.5, 6), Pion(B, 10, 7.5)), AllerVers(11.5, 6), AllerVers(10, 4.5));

        Assert.Single(tour.ContactsEtablis);
    }

    [Fact]
    public void Un_contact_n_arrete_que_les_pions_concernes()
    {
        var tour = Executer(
            Etat(Pion(A, 8, 3), Pion(A, 8, 9), Pion(B, 11, 3)),
            AllerVers(11, 3), AllerVers(11, 9), Attendre);

        Assert.Equal(9.5, tour.Etat.Pions[0].Position.X, 6);
        Assert.Equal(new Position(11, 9), tour.Etat.Pions[1].Position);
    }

    [Fact]
    public void Deux_allies_ne_finissent_pas_au_meme_endroit()
    {
        var tour = Executer(
            Etat(Pion(A, 5, 5), Pion(A, 5, 7), Pion(B, 18, 6)),
            AllerVers(7, 6), AllerVers(7, 6), Attendre);

        Assert.True(tour.Etat.Pions[0].Position.DistanceVers(tour.Etat.Pions[1].Position) >= 0.9 - 1e-6);
    }

    [Fact]
    public void Un_allie_peut_prendre_la_place_liberee_par_un_autre()
    {
        var tour = Executer(
            Etat(Pion(A, 5, 6), Pion(A, 6, 6), Pion(B, 18, 6)),
            AllerVers(8, 6), AllerVers(9, 6), Attendre);

        Assert.Equal(new Position(8, 6), tour.Etat.Pions[0].Position);
        Assert.Equal(new Position(9, 6), tour.Etat.Pions[1].Position);
    }

    [Fact]
    public void L_attaquant_suit_celui_qui_rompt()
    {
        var etat = AvecJauge(Etat(Pion(A, 8, 6), Pion(B, 9.5, 6)), 4.5);

        var tour = Executer(etat, Contre(1, Manoeuvre.Attaquer), Rompre);

        Assert.Equal(new Position(9.5, 6), tour.Etat.Pions[0].Position);
        Assert.Equal(new Position(11, 6), tour.Etat.Pions[1].Position);
        Assert.Equal(0.5, Assert.Single(tour.Etat.Duels).Jauge);
        Assert.Empty(tour.ContactsRompus);
    }

    [Fact]
    public void Rompre_sans_etre_suivi_separe_et_annule_l_avantage()
    {
        var etat = AvecJauge(Etat(Pion(A, 8, 6), Pion(B, 9.5, 6)), 4.5);

        var tour = Executer(etat, Contre(1, Manoeuvre.Attaquer) with { Suit = false }, Rompre);

        Assert.Single(tour.ContactsRompus);
        Assert.Empty(tour.Etat.Duels);
        Assert.Equal(new Position(8, 6), tour.Etat.Pions[0].Position);
    }

    [Fact]
    public void Rompre_dos_au_bord_est_impossible()
    {
        var etat = Etat(Pion(A, 17.5, 6), Pion(B, 19, 6));

        Assert.False(_moteur.PeutRompre(etat, 1));
        Assert.True(_moteur.PeutRompre(etat, 0));
        Assert.Throws<InvalidOperationException>(() => Executer(etat, Contre(1, Manoeuvre.Attaquer), Rompre));
    }

    [Fact]
    public void Rompre_eloigne_de_tous_les_adversaires()
    {
        var etat = Etat(Pion(A, 10, 6), Pion(B, 11, 5), Pion(B, 11, 7));

        var tour = Executer(etat, Rompre, Attendre, Attendre);

        Assert.Equal(8.5, tour.Etat.Pions[0].Position.X, 6);
        Assert.Equal(6, tour.Etat.Pions[0].Position.Y, 6);
        Assert.Equal(2, tour.ContactsRompus.Count);
    }

    [Fact]
    public void Un_combattant_pris_en_tenaille_ne_peut_pas_rompre()
    {
        Assert.False(_moteur.PeutRompre(Etat(Pion(A, 10, 6), Pion(B, 11.5, 6), Pion(B, 8.5, 6)), 0));
    }

    [Fact]
    public void Un_allie_dans_le_dos_empeche_de_rompre()
    {
        Assert.False(_moteur.PeutRompre(Etat(Pion(A, 10, 6), Pion(B, 11.5, 6), Pion(A, 8.4, 6)), 0));
    }

    [Fact]
    public void Un_attaquant_retenu_par_un_autre_adversaire_ne_suit_pas()
    {
        var etat = Etat(Pion(A, 10, 6), Pion(B, 11.5, 6), Pion(B, 8.5, 6));

        var tour = Executer(etat, Contre(1, Manoeuvre.Attaquer), Rompre, Attendre);

        Assert.Equal(new Position(10, 6), tour.Etat.Pions[0].Position);
        Assert.Equal(1, Assert.Single(tour.ContactsRompus).Second);
    }

    [Fact]
    public void Les_points_se_repartissent_entre_les_duels()
    {
        // Attaque de 2 contre 3 en défense, puis attaque de 5 reçue avec 3 + 1 en défense et le bonus de parade.
        var etat = Etat(Pion(A, 10, 6, defense: 3), Pion(B, 11.5, 6, defense: 0), Pion(B, 8.5, 6));
        var ordre = Contre(1, Manoeuvre.Attaquer, 4).Affecter(2, new Affectation(Manoeuvre.Parer, 0));

        var tour = Executer(etat, ordre, Attendre, Contre(0, Manoeuvre.Attaquer));

        Assert.Equal(4, tour.Etat.Duels.Single(d => d.Second == 1).Jauge);
        Assert.Equal(-2, tour.Etat.Duels.Single(d => d.Second == 2).Jauge);
    }

    [Fact]
    public void Depasser_sa_capacite_est_interdit()
    {
        var etat = Etat(Pion(A, 8, 6), Pion(B, 9.5, 6));

        Assert.Throws<InvalidOperationException>(
            () => Executer(etat, Contre(1, Manoeuvre.Attaquer, 5.5), Attendre));
    }

    [Fact]
    public void Un_ordre_reste_valable_tant_que_la_situation_ne_change_pas()
    {
        var etat = Etat(Pion(A, 8, 6), Pion(B, 9.5, 6));
        var parer = Contre(1, Manoeuvre.Parer);

        var apres = Executer(etat, parer, Contre(0, Manoeuvre.Attaquer)).Etat;

        Assert.True(MoteurAffrontement.ResteValable(parer, 0, etat, apres));
    }

    [Fact]
    public void Une_blessure_annule_l_ordre_du_blesse_seulement()
    {
        var etat = Etat(Pion(A, 8, 6), Pion(B, 9.5, 6));
        var blesse = etat with
        {
            Pions = [etat.Pions[0] with { Combattant = etat.Pions[0].Combattant.Subir(Blessure.Legere) }, etat.Pions[1]],
        };

        Assert.False(MoteurAffrontement.ResteValable(Contre(1, Manoeuvre.Parer), 0, etat, blesse));
        Assert.True(MoteurAffrontement.ResteValable(Contre(0, Manoeuvre.Parer), 1, etat, blesse));
    }

    [Fact]
    public void Un_nouvel_adversaire_ou_un_contact_rompu_annule_l_ordre()
    {
        var seul = Etat(Pion(A, 10, 6), Pion(B, 11.5, 6), Pion(B, 4, 6));
        var encercle = Etat(Pion(A, 10, 6), Pion(B, 11.5, 6), Pion(B, 8.5, 6));

        Assert.False(MoteurAffrontement.ResteValable(Contre(1, Manoeuvre.Parer), 0, seul, encercle));
        Assert.False(MoteurAffrontement.ResteValable(Contre(1, Manoeuvre.Parer), 0, encercle, seul));
    }

    [Fact]
    public void Rompre_ne_vaut_que_pour_un_tour()
    {
        var etat = Etat(Pion(A, 8, 6), Pion(B, 9.5, 6));

        Assert.False(MoteurAffrontement.ResteValable(Rompre, 0, etat, etat));
    }

    [Fact]
    public void Une_destination_lointaine_reste_valable_jusqu_a_l_arrivee()
    {
        var etat = Etat(Pion(A, 2, 3), Pion(B, 18, 10));
        var ordre = AllerVers(7, 3);

        var enRoute = Executer(etat, ordre, Attendre).Etat;
        var arrive = Executer(enRoute, ordre, Attendre).Etat;

        Assert.True(MoteurAffrontement.ResteValable(ordre, 0, etat, enRoute));
        Assert.Equal(new Position(7, 3), arrive.Pions[0].Position);
        Assert.False(MoteurAffrontement.ResteValable(ordre, 0, enRoute, arrive));
        Assert.True(MoteurAffrontement.ResteValable(Attendre, 1, enRoute, arrive));
    }

    [Fact]
    public void Un_combattant_hors_de_combat_quitte_ses_duels()
    {
        var etat = AvecJauge(Etat(Pion(A, 8, 6), Pion(B, 9.5, 6)), 4.5);

        var tour = Executer(etat, Contre(1, Manoeuvre.Attaquer), Attendre);

        Assert.Equal(new CoupPorte(0, 1, Blessure.HorsDeCombat), Assert.Single(tour.Coups));
        Assert.Empty(tour.Etat.Duels);
        Assert.Empty(tour.ContactsRompus);
        Assert.Equal(A, tour.Etat.Vainqueur);
        Assert.Throws<InvalidOperationException>(() => Executer(tour.Etat, Attendre, Attendre));
    }

    [Theory]
    [InlineData(5, 5, 5, 6, 5, 7)]
    [InlineData(5, 4, 5, 6, 5, 8)]
    [InlineData(4, 6, 5, 6, 6, 6)]
    [InlineData(5, 6, 5, 7, 5, 8)]
    [InlineData(9, 10, 5, 6, 9, 2)]
    public void Les_allies_encerclent_leur_cible_par_defaut(double x1, double y1, double x2, double y2, double x3, double y3)
    {
        var etat = Etat(Pion(A, x1, y1), Pion(A, x2, y2), Pion(A, x3, y3), Pion(B, 9, 6));
        for (var i = 0; i < 5 && etat.Duels.Count < 3; i++)
        {
            var ordres = _moteur.ProposerOrdres(etat);
            ordres[3] = Attendre;
            etat = _moteur.Executer(etat, [.. ordres.Select(o => o with { Affectations = new Dictionary<int, Affectation>() })], new Random(1)).Etat;
        }

        Assert.Equal(3, etat.Duels.Count);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(2, 3)]
    [InlineData(3, 3)]
    public void Les_ordres_par_defaut_menent_a_une_issue(int premiers, int seconds)
    {
        var moteur = new MoteurAffrontement(ReglesDuel.ParDefaut, ReglesDeplacement.ParDefaut);
        for (var graine = 0; graine < 50; graine++)
        {
            var alea = new Random(graine);
            var etat = moteur.Demarrer(new Terrain(20, 12),
            [
                .. Enumerable.Range(0, premiers).Select(i => Pion(A, 4, 4 + 2 * i, defense: 3)),
                .. Enumerable.Range(0, seconds).Select(i => Pion(B, 16, 4 + 2 * i, defense: 3)),
            ]);

            while (!etat.EstTermine && etat.Tour < 1000)
            {
                etat = moteur.Executer(etat, moteur.ProposerOrdres(etat), alea).Etat;
            }

            Assert.True(etat.EstTermine);
        }
    }
}
