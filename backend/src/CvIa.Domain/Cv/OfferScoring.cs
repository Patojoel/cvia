namespace CvIa.Domain.Cv;

/// <summary>
/// UC-094 R2 à R7 : transforme le jugement de l'assistant en score. Ce que l'assistant affirme sans ligne du CV est absent ; une mission veut une
/// mission pour preuve ; une compétence seulement listée ne prouve pas qu'elle a servi.
/// </summary>
public static class OfferScoring
{
    public const int MaxQuestions = 6;
    private const int MaxQuestion = 160;
    private const int MaxProof = 200;

    /// <summary>
    /// Le score d'un CV sur une grille. Avec <paramref name="before"/> (R7), le score du même candidat avant l'adaptation, une demande déjà prouvée ne
    /// baisse pas.
    /// </summary>
    public static OfferScore Judge(OfferGrid grid, OfferJudgement judgement, CvDocument cv, DateTimeOffset now, OfferScore? before = null)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(judgement);
        var lines = CvLines.Of(cv);
        var questions = 0;
        var demands = new List<OfferDemand>();
        foreach (var (demand, index) in grid.Demands.Select((demand, index) => (demand, index)))
        {
            var verdict = judgement.Verdicts.FirstOrDefault(v => v.Demand == index);
            var found = Find(demand, verdict, cv, lines);
            var previous = before?.Demands.FirstOrDefault(d => d.Label == demand.Label);
            if (previous is not null && OfferDemandLevels.RankOf(previous.Level) > OfferDemandLevels.RankOf(found.Level))
            {
                found = previous;
            }

            if (!found.IsFound && verdict is not null && questions < MaxQuestions && SafeText.Line(verdict.Question, MaxQuestion, numbers: false) is { Length: > 0 } question)
            {
                questions++;
                found = found with
                {
                    Question = question,
                    Statement = SafeText.Line(verdict.Statement, CvDocumentRules.ShortText, numbers: false),
                    HelpStatement = SafeText.Line(verdict.HelpStatement, CvDocumentRules.ShortText, numbers: false),
                };
            }

            demands.Add(found);
        }

        return new OfferScore(demands, ExperienceOf(grid, judgement, cv, now), DiplomaOf(grid, judgement, lines));
    }

    /// <summary>
    /// Après une retouche du CV adapté : une demande garde son niveau tant que la ligne qui la prouvait est toujours dans le CV. Le reste suit le
    /// nouveau jugement.
    /// </summary>
    public static OfferScore? StillTrue(OfferScore? score, CvDocument cv)
    {
        var texts = CvLines.Of(cv).Select(line => Clip(line.Text)).ToHashSet(StringComparer.Ordinal);
        return score is null ? null : score with { Demands = score.Demands.Where(demand => demand.IsFound && texts.Contains(demand.Proof)).ToList() };
    }

    private static OfferDemand Find(GridDemand demand, DemandVerdict? verdict, CvDocument cv, IReadOnlyList<CvLine> lines)
    {
        var absent = new OfferDemand(demand.Label, "", "", "", "", "") { Kind = demand.Kind, IsEssential = demand.IsEssential };
        var evidence = lines.Where(line => verdict?.Evidence.Contains(line.Id) == true).ToList();
        if (verdict?.Verdict is not (DemandVerdict.Covered or DemandVerdict.Partial) || evidence.Count == 0)
        {
            return absent;
        }

        var done = evidence.Where(IsDone).ToList();
        var isCovered = verdict.Verdict == DemandVerdict.Covered && demand.Kind switch
        {
            OfferDemandKinds.Mission => done.Count > 0,
            OfferDemandKinds.Language => true,
            _ => evidence.Exists(line => line.Id[0] is not ('S' or 'U')),
        };
        if (!isCovered && demand.Kind != OfferDemandKinds.Mission && lines.FirstOrDefault(line => IsDone(line) && Says(line.Text, demand)) is { } used)
        {
            // L'outil est dans les compétences, et une mission le nomme : il a servi.
            (isCovered, done) = (true, [used]);
        }

        var proof = done.Count > 0 ? done[0] : evidence[0];
        var said = string.Join('\n', evidence.Concat(done).Select(line => line.Text).Append(cv.Identity.Headline).Append(cv.Summary));
        var (section, place) = CvLines.PlaceOf(cv, proof.Id);
        return absent with
        {
            FoundIn = section,
            FoundAt = place,
            Proof = Clip(proof.Text),
            Level = !isCovered ? OfferDemandLevels.Partial : Says(said, demand) ? OfferDemandLevels.Proven : OfferDemandLevels.Reworded,
        };
    }

    private static bool Says(string text, GridDemand demand) => CvWords.Says(text, demand.Label) || CvWords.Says(text, demand.Wording);

    /// <summary>Une ligne qui dit ce que la personne a fait : mission, projet ou bénévolat.</summary>
    private static bool IsDone(CvLine line) => line.Id[0] is 'M' or 'P' or 'V';

    /// <summary>R5 : les mois distincts passés dans les postes du même métier ; deux postes en même temps ne comptent qu'une fois.</summary>
    private static OfferExperience? ExperienceOf(OfferGrid grid, OfferJudgement judgement, CvDocument cv, DateTimeOffset now)
    {
        if (grid.Years == 0)
        {
            return null;
        }

        var current = (now.Year * 12) + now.Month - 1;
        var months = new HashSet<int>();
        foreach (var job in cv.Experiences.Where((_, i) => judgement.RelatedJobs.Contains(CvLines.JobTitle(i))))
        {
            if (MonthOf(job.Start, january: true) is { } start)
            {
                var end = Math.Min(current, job.End.Length == 0 ? current : MonthOf(job.End, january: false) ?? start);
                months.UnionWith(Enumerable.Range(start, Math.Clamp(end - start + 1, 0, 12 * OfferGridRules.MaxYears * 2)));
            }
        }

        return new OfferExperience(grid.Years, months.Count);
    }

    /// <summary>« 2022 » ou « 2022-05 » en numéro de mois ; <c>null</c> si ce n'est pas une date.</summary>
    private static int? MonthOf(string date, bool january)
    {
        var parts = date.Split('-');
        if (parts[0].Length != 4 || !int.TryParse(parts[0], out var year))
        {
            return null;
        }

        var month = parts.Length > 1 && int.TryParse(parts[1], out var parsed) && parsed is >= 1 and <= 12 ? parsed : january ? 1 : 12;
        return (year * 12) + month - 1;
    }

    private static OfferDiploma? DiplomaOf(OfferGrid grid, OfferJudgement judgement, IReadOnlyList<CvLine> lines)
    {
        if (grid.DiplomaLevel == OfferGridRules.NoDiploma)
        {
            return null;
        }

        // Un diplôme sans ligne dans le CV n'existe pas (R2).
        var line = lines.FirstOrDefault(l => l.Id == judgement.DiplomaLine && l.Id[0] == 'E');
        return line is null
            ? new OfferDiploma(grid.DiplomaLevel, grid.DiplomaField, OfferGridRules.NoDiploma, false, "")
            : new OfferDiploma(
                grid.DiplomaLevel, grid.DiplomaField, Math.Clamp(judgement.DiplomaLevel, OfferGridRules.NoDiploma, OfferGridRules.MaxDiplomaLevel),
                judgement.DiplomaFits, Clip(line.Text));
    }

    private static string Clip(string text) => text.Trim() is var trimmed && trimmed.Length <= MaxProof ? trimmed : trimmed[..MaxProof];
}