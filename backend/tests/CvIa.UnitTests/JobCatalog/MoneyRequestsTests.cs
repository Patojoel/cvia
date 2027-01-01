using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-120 R8 : une annonce qui demande de l'argent est refusée, le doute aussi.</summary>
public sealed class MoneyRequestsTests
{
    [Theory]
    [InlineData("Prévoir 15 000 FCFA de frais de dossier.")]
    [InlineData("Des frais d'inscription seront demandés")]
    [InlineData("Envoyez 5000 FCFA par Orange Money au recruteur")]
    [InlineData("Une caution de 20.000 XAF est à verser")]
    [InlineData("A registration fee applies")]
    [InlineData("You must pay a $50 deposit")]
    [InlineData("Aucune expérience exigée. Payer 10 000 F CFA à l'inscription")]
    public void UC120_R8_money_asked_to_the_candidate_is_seen(string text) => Assert.True(MoneyRequests.Asks(text));

    [Theory]
    [InlineData("Aucun frais")]
    [InlineData("Aucun frais de dossier ne sera demandé.")]
    [InlineData("We never charge any fee")]
    [InlineData("Salaire : 250 000 FCFA par mois")]
    [InlineData("Vous gérez les paiements des clients et les frais de mission")]
    [InlineData("Recrutement gratuit, sans frais")]
    public void UC120_R8_an_announcement_that_asks_nothing_is_kept(string text) => Assert.False(MoneyRequests.Asks(text));

    [Theory]
    [InlineData("Versez 15 000 F avant l'entretien")]
    [InlineData("Payer 15000frs à l'inscription")]
    [InlineData("Payez quinze mille francs avant l'entretien")]
    [InlineData("Formation gratuite, versez 15 000 FCFA de frais de dossier par Orange Money")]
    [InlineData("Aucun frais caché : envoyez 15 000 FCFA par MoMo")]
    [InlineData("Prévoir 10.000 FCFA pour le dossier")]
    public void UC120_R8_money_written_in_other_ways_is_seen(string text) => Assert.True(MoneyRequests.Asks(text));

    [Theory]
    [InlineData("Salaire : 250 000 F par mois")]
    [InlineData("Salaire de deux cent mille francs")]
    [InlineData("Aucun frais ne vous sera demandé")]
    [InlineData("Nous payons vos frais de transport")]
    [InlineData("Gérer les paiements des clients")]
    [InlineData("Poste de caissier (H/F), 2 F/H recherchés")]
    public void UC120_R8_a_salary_or_a_duty_about_money_is_kept(string text) => Assert.False(MoneyRequests.Asks(text));

    [Theory]
    [InlineData("Comptable\nUn paiement de garantie vous sera précisé.")]
    [InlineData("Comptable\nPrévoyez une somme pour le badge.")]
    [InlineData("Comptable\nContact Orange Money au bureau.")]
    public void UC120_R8_a_money_word_outside_the_salary_asks_for_a_second_opinion(string text) =>
        Assert.True(MoneyRequests.Mentions(text, "250 000 FCFA"));

    // Relecture du 2026-12-31 : sans monnaie écrite, au tutoiement, derrière une négation ou un salaire.
    [Theory]
    [InlineData("Envoie 5000 au 699123456 pour réserver ta place")]
    [InlineData("Envoyez 10 000 par OM pour valider votre candidature")]
    [InlineData("Envoyez 10 000 au numéro ci-dessous pour valider votre candidature")]
    [InlineData("Faire un dépôt OM de 5000 au 699 12 34 56")]
    [InlineData("Envoyez 10k pour valider votre place")]
    [InlineData("Envoie 2000 au numéro du recruteur")]
    [InlineData("Venir avec 10 mille pour le dossier")]
    [InlineData("Coût du dossier : 5 000")]
    [InlineData("Send 5000 to 677123456 to confirm your slot")]
    [InlineData("Come with 10 000 on interview day")]
    [InlineData("Formation gratuite, caution de 10 000 FCFA à remettre au responsable")]
    [InlineData("Recrutement gratuit, prévoir 10 000 FCFA pour la tenue")]
    [InlineData("No fees, only a caution of 10,000 FCFA refundable")]
    [InlineData("Salaire : 150 000 FCFA, tenue de 20 000 FCFA à votre charge")]
    [InlineData("Salaire : 250 000 FCFA, tenue de 20 000 FCFA à votre charge")]
    [InlineData("Prévoir 250 000 FCFA à l'accueil")]
    [InlineData("250 000 FCFA à l'accueil le jour de l'entretien")]
    public void UC120_R8_a_disguised_request_always_gets_a_second_opinion(string sentence)
    {
        var text = $"Comptable\n{sentence}\nÉcrivez-nous.";

        Assert.True(MoneyRequests.Asks(text) || MoneyRequests.Mentions(text, "250 000 FCFA"));
    }

    [Theory]
    [InlineData("Comptable\nSalaire : 250 000 FCFA")]
    [InlineData("Comptable\n250 000 FCFA")]
    [InlineData("Comptable\nRémunération\n250 000 FCFA net par mois")]
    [InlineData("Comptable\nEnvoyez votre CV au 699 12 34 56 avant le 15/01/2027")]
    [InlineData("Comptable\nEnvoyez votre CV en 2027")]
    [InlineData("Comptable\nSend your CV to 677123456")]
    [InlineData("Comptable\nAucun frais.\nÉcrivez-nous.")]
    [InlineData("Comptable\nEnvoyez votre CV avant le 15.")]
    public void UC120_R8_the_salary_alone_asks_for_nothing_more(string text) =>
        Assert.False(MoneyRequests.Mentions(text, "250 000 FCFA"));

    [Theory]
    [InlineData("1 ")]
    [InlineData("a.")]
    public void UC120_R7_a_trapped_text_is_judged_at_once(string piece)
    {
        var text = string.Concat(Enumerable.Repeat(piece, 7_500));

        // Aucune de ces lectures ne doit dépasser le temps laissé à une expression régulière.
        Assert.False(MoneyRequests.Asks(text));
        Assert.True(PostingText.Scrub(text).Length <= text.Length);
    }
}