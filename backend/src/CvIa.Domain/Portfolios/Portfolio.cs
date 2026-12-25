using CvIa.Domain.Portfolios.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Portfolios;

/// <summary>
/// Un projet du portfolio. Son id vient du front. <see cref="Role"/>, <see cref="Description"/> et <see cref="Links"/> sont facultatifs.
/// </summary>
public sealed record PortfolioProject(
    Guid Id, string Title, string Role, string Description, IReadOnlyList<string> Links, IReadOnlyList<PortfolioImage> Images)
{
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

/// <summary>Une image d'un projet ; <see cref="NewContent"/> (WebP) seulement quand elle vient d'être ajoutée.</summary>
public sealed record PortfolioImage(Guid Id, byte[]? NewContent = null);

/// <summary>
/// UC-101 : le portfolio du compte (un seul, son id est celui du compte) : un modèle, une présentation et des projets dans l'ordre. Le nom,
/// le métier, les compétences et le contact viennent du CV global au moment de la lecture : ils ne sont pas recopiés ici.
/// </summary>
public sealed class Portfolio : AggregateRoot
{
    private readonly List<PortfolioProject> _projects;

    private Portfolio(Guid userId, DateTimeOffset now)
        : base(userId)
    {
        _projects = [];
        Template = PortfolioTemplates.General;
        Intro = "";
        UpdatedAt = now;
    }

    private Portfolio(Guid userId, string template, string intro, IEnumerable<PortfolioProject> projects, DateTimeOffset updatedAt, int version)
        : base(userId, version)
    {
        _projects = [.. projects];
        Template = template;
        Intro = intro;
        UpdatedAt = updatedAt;
    }

    public Guid UserId => Id;

    /// <summary>Une valeur de <see cref="PortfolioTemplates"/>.</summary>
    public string Template { get; private set; }

    /// <summary>Vide : la page montre le résumé du CV.</summary>
    public string Intro { get; private set; }

    public IReadOnlyList<PortfolioProject> Projects => _projects;

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Portfolio Create(Guid userId, DateTimeOffset now) => new(userId, now);

    public static Portfolio Restore(
        Guid userId, string template, string intro, IEnumerable<PortfolioProject> projects, DateTimeOffset updatedAt, int version) =>
        new(userId, template, intro, projects, updatedAt, version);

    public void Present(string template, string intro, DateTimeOffset now)
    {
        if (!PortfolioTemplates.All.Contains(template))
        {
            throw new PortfolioTemplateUnknown();
        }

        Template = template;
        Intro = PortfolioRules.Text(intro, PortfolioRules.MaxIntro);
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
    public void AddImage(Guid projectId, Guid imageId, byte[] webp, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(imageId, Guid.Empty);
        if (!Expects(projectId, imageId))
        {
            return;
        }

        var index = IndexOf(projectId);
        var project = _projects[index];
        _projects[index] = project with { Images = [.. project.Images, new PortfolioImage(imageId, webp)] };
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

    /// <summary>Le portfolio part avec ses projets et ses images ; sa page publique se ferme.</summary>
    public void Delete(DateTimeOffset now) => Record(new PortfolioDeleted(UserId, now));

    private int IndexOf(Guid projectId)
    {
        var index = _projects.FindIndex(p => p.Id == projectId);
        return index < 0 ? throw new PortfolioProjectNotFound() : index;
    }
}

public interface IPortfolioRepository
{
    Task<Portfolio?> Find(Guid userId, CancellationToken cancellationToken);

    /// <summary>Enregistre le portfolio, ses projets et le contenu des images ajoutées ; efface ce qui n'y est plus.</summary>
    Task Save(Portfolio portfolio, CancellationToken cancellationToken);

    Task Delete(Portfolio portfolio, CancellationToken cancellationToken);
}