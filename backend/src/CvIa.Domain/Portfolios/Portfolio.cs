using CvIa.Domain.Portfolios.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Portfolios;

/// <summary>
/// Un projet du portfolio. Son id vient du front. <see cref="Role"/>, <see cref="Description"/> et <see cref="Links"/> sont facultatifs.
/// </summary>
public sealed record PortfolioProject(
    Guid Id, string Title, string Role, string Description, IReadOnlyList<string> Links, IReadOnlyList<PortfolioImage> Images)
{
    public string Year { get; init; } = "";

    /// <summary>Le lieu ou le client.</summary>
    public string Place { get; init; } = "";

    /// <summary>UC-109 R6 : l'année et le lieu, facultatifs.</summary>
    public PortfolioProject WithFacts(string year, string place) => this with
    {
        Year = PortfolioRules.Line(year, PortfolioRules.MaxYear),
        Place = PortfolioRules.Line(place, PortfolioRules.MaxPlace),
    };

    /// <summary>R3, R4 : textes dans leurs bornes, un titre, trois liens au plus.</summary>
    public static PortfolioProject Of(Guid id, string title, string role, string description, IReadOnlyList<string> links)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        var clean = PortfolioRules.Text(title, PortfolioRules.MaxTitle);
        if (clean.Length == 0 || links.Count > PortfolioRules.MaxLinks)
        {
            throw new PortfolioProjectInvalid();
        }

        return new PortfolioProject(
            id, clean, PortfolioRules.Text(role, PortfolioRules.MaxTitle), PortfolioRules.Text(description, PortfolioRules.MaxDescription),
            [.. links.Select(PortfolioRules.Link).Distinct(StringComparer.Ordinal)], []);
    }
}

/// <summary>Une image refaite en WebP et sa taille en pixels, que la page réserve avant de l'afficher (UC-118 R4).</summary>
public sealed record PortfolioPicture(byte[] Content, int Width, int Height);

/// <summary>Une image d'un projet ; <see cref="New"/> seulement quand elle vient d'être ajoutée.</summary>
public sealed record PortfolioImage(Guid Id, PortfolioPicture? New = null);

/// <summary>
/// UC-101, UC-109 : le portfolio du compte (un seul, son id est celui du compte) : un modèle et son style, une présentation et des projets
/// dans l'ordre. Le nom, le métier, les compétences et le contact viennent du CV global au moment de la lecture : ils ne sont pas recopiés ici.
/// </summary>
public sealed class Portfolio : AggregateRoot
{
    private readonly List<PortfolioProject> _projects;

    private Portfolio(Guid userId, DateTimeOffset now)
        : base(userId)
    {
        _projects = [];
        Template = PortfolioTemplates.Mosaique;
        Headline = "";
        Intro = "";
        UpdatedAt = now;
    }

    private Portfolio(Guid userId, PortfolioState state, int version)
        : base(userId, version)
    {
        _projects = [.. state.Projects];
        Template = state.Template;
        Headline = state.Headline;
        Intro = state.Intro;
        Style = state.Style;
        UpdatedAt = state.UpdatedAt;
    }

    public Guid UserId => Id;

    /// <summary>Une valeur de <see cref="PortfolioTemplates"/>.</summary>
    public string Template { get; private set; }

    /// <summary>La phrase d'accueil ; vide : la page montre le métier du CV.</summary>
    public string Headline { get; private set; }

    /// <summary>Vide : la page montre le résumé du CV.</summary>
    public string Intro { get; private set; }

    /// <summary><c>null</c> tant que le candidat n'a pas enregistré l'apparence.</summary>
    public PortfolioStyle? Style { get; private set; }

    public IReadOnlyList<PortfolioProject> Projects => _projects;

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Portfolio Create(Guid userId, DateTimeOffset now) => new(userId, now);

    public static Portfolio Restore(Guid userId, PortfolioState state, int version) => new(userId, state, version);

    public void Present(PortfolioAppearance appearance, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(appearance);
        if (!PortfolioTemplates.All.Contains(appearance.Template))
        {
            throw new PortfolioTemplateUnknown();
        }

        var style = PortfolioStyle.Of(appearance.Palette, appearance.HiddenSections);
        var headline = PortfolioRules.Line(appearance.Headline, PortfolioRules.MaxHeadline);
        Intro = PortfolioRules.Text(appearance.Intro, PortfolioRules.MaxIntro);
        Headline = headline;
        Template = appearance.Template;
        Style = style;
        UpdatedAt = now;
    }

    /// <summary>Ajoute le projet à la fin, ou remplace celui qui a cet id en gardant sa place et ses images.</summary>
    public void SaveProject(PortfolioProject project, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(project);
        var index = _projects.FindIndex(p => p.Id == project.Id);
        if (index < 0 && _projects.Count >= PortfolioRules.MaxProjects)
        {
            throw new PortfolioProjectLimit();
        }

        if (index < 0)
        {
            _projects.Add(project with { Images = [] });
        }
        else
        {
            _projects[index] = project with { Images = _projects[index].Images };
        }

        UpdatedAt = now;
    }

    public void RemoveProject(Guid projectId, DateTimeOffset now)
    {
        _projects.RemoveAt(IndexOf(projectId));
        UpdatedAt = now;
    }

    /// <summary>
    /// Vrai si l'image est nouvelle et a sa place dans ce projet, faux si elle y est déjà (envoi répété). À demander avant de refaire
    /// l'image, ce qui coûte cher au serveur.
    /// </summary>
    public bool Expects(Guid projectId, Guid imageId)
    {
        var images = _projects[IndexOf(projectId)].Images;
        if (images.Any(i => i.Id == imageId))
        {
            return false;
        }

        return images.Count < PortfolioRules.MaxImages ? true : throw new PortfolioImageLimit();
    }

    /// <summary>Le même id une seconde fois ne change rien.</summary>
    public void AddImage(Guid projectId, Guid imageId, PortfolioPicture picture, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(imageId, Guid.Empty);
        if (!Expects(projectId, imageId))
        {
            return;
        }

        var index = IndexOf(projectId);
        var project = _projects[index];
        _projects[index] = project with { Images = [.. project.Images, new PortfolioImage(imageId, picture)] };
        UpdatedAt = now;
    }

    public void RemoveImage(Guid projectId, Guid imageId, DateTimeOffset now)
    {
        var index = IndexOf(projectId);
        var kept = _projects[index].Images.Where(i => i.Id != imageId).ToList();
        if (kept.Count == _projects[index].Images.Count)
        {
            throw new PortfolioImageNotFound();
        }

        _projects[index] = _projects[index] with { Images = kept };
        UpdatedAt = now;
    }

    private int IndexOf(Guid projectId)
    {
        var index = _projects.FindIndex(p => p.Id == projectId);
        return index < 0 ? throw new PortfolioProjectNotFound() : index;
    }
}

/// <summary>Le portfolio tel qu'il est enregistré, relu sans rejouer de règle.</summary>
public sealed record PortfolioState(
    string Template, string Headline, string Intro, PortfolioStyle? Style, IEnumerable<PortfolioProject> Projects, DateTimeOffset UpdatedAt);

public interface IPortfolioRepository
{
    Task<Portfolio?> Find(Guid userId, CancellationToken cancellationToken);

    /// <summary>Enregistre le portfolio, ses projets et le contenu des images ajoutées ; efface ce qui n'y est plus.</summary>
    Task Save(Portfolio portfolio, CancellationToken cancellationToken);

    Task Delete(Portfolio portfolio, CancellationToken cancellationToken);
}