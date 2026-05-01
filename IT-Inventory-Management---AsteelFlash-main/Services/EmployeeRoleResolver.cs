namespace ITStockM.Services;

/// <summary>
/// Convertit le libellé <see cref="Models.ITStockManagment.Employee.Post"/> (affichage en base) vers un rôle
/// canonique pour l’autorisation : SuperAdmin, Admin, Purchasing, PDR.
/// Priorité : <c>EmployeePostRoleMap</c> (appsettings) &gt; alias intégrés &gt; heuristiques.
/// Si rien ne correspond, on retombe sur <c>Purchasing</c> (accès opérationnel) pour éviter un écran vide ; affinez avec <c>EmployeePostRoleMap</c>.
/// </summary>
public class EmployeeRoleResolver
{
    public static readonly string[] CanonicalRoles = { "SuperAdmin", "Admin", "Purchasing", "PDR" };

    /// <summary>Alias FR/EN courants : même sens que les anciens intitulés Admin, SuperAdmin, Purchasing, PDR.</summary>
    private static readonly Dictionary<string, string> BuiltInDisplayAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Super administrateur"] = "SuperAdmin",
        ["Super Administrateur"] = "SuperAdmin",
        ["Super-Administrateur"] = "SuperAdmin",
        ["Super Admin"] = "SuperAdmin",
        ["Administrateur principal"] = "SuperAdmin",
        ["Administrateur"] = "Admin",
        ["Administrateur IT"] = "Admin",
        ["Admin IT"] = "Admin",
        ["Administrateur système"] = "Admin",
        ["Responsable IT"] = "Admin",
        ["Infrastructure"] = "Admin",
        ["Infrastructure IT"] = "Admin",
        ["Infra"] = "Admin",
        ["Service IT"] = "Admin",
        ["Professional IT"] = "Admin",
        ["Professionnel IT"] = "Admin",
        ["IT Professional"] = "Admin",
        ["Expert IT"] = "Admin",
        ["Consultant IT"] = "Admin",
        ["Achats"] = "Purchasing",
        ["Achat"] = "Purchasing",
        ["Service achats"] = "Purchasing",
        ["Service Achats"] = "Purchasing",
        ["Acheteur"] = "Purchasing",
        ["Acheteur IT"] = "Purchasing",
        ["Approvisionnement"] = "Purchasing",
        ["Responsable achats"] = "Purchasing",
        ["Responsable des achats"] = "Purchasing",
        ["Purchasing"] = "Purchasing",
        ["Buyer"] = "Purchasing",
        ["PDR"] = "PDR",
        ["Service PDR"] = "PDR",
        ["Référent PDR"] = "PDR",
        ["Referent PDR"] = "PDR",
        ["Pôle PDR"] = "PDR",
        ["Pole PDR"] = "PDR",
        ["Responsable des pièces de rechange"] = "PDR",
        ["Responsable pièces de rechange"] = "PDR",
        ["Gestionnaire de stock"] = "PDR",
        ["Magasinier"] = "PDR",
    };

    private readonly Dictionary<string, string> _configMap;

    public EmployeeRoleResolver(IConfiguration configuration)
    {
        _configMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var section = configuration.GetSection("EmployeePostRoleMap");
        foreach (var child in section.GetChildren())
        {
            var key = child.Key?.Trim();
            var val = child.Value?.Trim();
            if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
            {
                _configMap[key] = val;
            }
        }
    }

    /// <summary>Rôle utilisé pour les claims, AuthorizeView et comparaisons (ex. userRole == "Admin").</summary>
    public string ToPolicyRole(string? postFromDb)
    {
        if (string.IsNullOrWhiteSpace(postFromDb))
        {
            return string.Empty;
        }

        var raw = postFromDb.Trim();

        foreach (var c in CanonicalRoles)
        {
            if (string.Equals(raw, c, StringComparison.OrdinalIgnoreCase))
            {
                return c;
            }
        }

        if (_configMap.TryGetValue(raw, out var fromConfig) && !string.IsNullOrWhiteSpace(fromConfig))
        {
            return NormalizeToCanonical(fromConfig) ?? fromConfig.Trim();
        }

        if (BuiltInDisplayAliases.TryGetValue(raw, out var fromBuiltIn))
        {
            return fromBuiltIn;
        }

        var guessed = GuessFromLabel(raw);
        if (guessed != null)
        {
            return guessed;
        }

        // Évite un claim « libellé libre » : aucune page [AuthorizeView Roles=…] ne correspond → contenu blanc.
        return "Purchasing";
    }

    private static string? NormalizeToCanonical(string value)
    {
        foreach (var c in CanonicalRoles)
        {
            if (string.Equals(value.Trim(), c, StringComparison.OrdinalIgnoreCase))
            {
                return c;
            }
        }

        return null;
    }

    /// <summary>Heuristiques : ordre important (ex. achats avant « admin » pour « administrateur des achats »).</summary>
    private static string? GuessFromLabel(string raw)
    {
        var lower = raw.ToLowerInvariant();
        var compact = lower.Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);

        if (compact.Contains("superadmin", StringComparison.Ordinal)
            || (lower.Contains("super", StringComparison.Ordinal) && lower.Contains("admin", StringComparison.Ordinal)))
        {
            return "SuperAdmin";
        }

        // Métier IT type « Admin » (ex. Professional IT) — avant Achats pour ne pas tomber dans le fallback Acheteur.
        if (LooksLikeItProfessionalAdminRole(lower))
        {
            return "Admin";
        }

        if (lower.Contains("achat", StringComparison.Ordinal)
            || lower.Contains("purchase", StringComparison.Ordinal)
            || lower.Contains("acheteur", StringComparison.Ordinal)
            || lower.Contains("approvisionnement", StringComparison.Ordinal))
        {
            return "Purchasing";
        }

        if (LooksLikePdrStockOrSparePartsRole(lower))
        {
            return "PDR";
        }

        if (lower.Contains("pdr", StringComparison.Ordinal))
        {
            return "PDR";
        }

        if (lower.Contains("admin", StringComparison.Ordinal)
            || lower.Contains("administrat", StringComparison.Ordinal))
        {
            return "Admin";
        }

        return null;
    }

    /// <summary>Postes « professionnel IT » / ingénierie IT (droits Admin), pas Purchasing.</summary>
    private static bool LooksLikeItProfessionalAdminRole(string lower)
    {
        if (lower.Contains("professional it", StringComparison.Ordinal)
            || lower.Contains("professionnel it", StringComparison.Ordinal)
            || lower.Contains("it professional", StringComparison.Ordinal))
        {
            return true;
        }

        if ((lower.Contains("professional", StringComparison.Ordinal) || lower.Contains("professionnel", StringComparison.Ordinal))
            && (lower.Contains(" it", StringComparison.Ordinal) || lower.StartsWith("it ", StringComparison.Ordinal) || lower.EndsWith(" it", StringComparison.Ordinal)))
        {
            return true;
        }

        if (lower.Contains("ingénieur it", StringComparison.Ordinal) || lower.Contains("ingenieur it", StringComparison.Ordinal))
        {
            return true;
        }

        if (lower.Contains("expert it", StringComparison.Ordinal) || lower.Contains("consultant it", StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    /// <summary>PDR / magasin / pièces de rechange (sans le mot « PDR » dans le libellé).</summary>
    private static bool LooksLikePdrStockOrSparePartsRole(string lower)
    {
        if (lower.Contains("magasinier", StringComparison.Ordinal))
        {
            return true;
        }

        if (lower.Contains("gestionnaire de stock", StringComparison.Ordinal)
            || lower.Contains("gestion du stock", StringComparison.Ordinal))
        {
            return true;
        }

        if (lower.Contains("responsable des pièces", StringComparison.Ordinal)
            || lower.Contains("responsable pièces", StringComparison.Ordinal))
        {
            return true;
        }

        var hasPiece = lower.Contains("pièce", StringComparison.Ordinal)
            || lower.Contains("pièces", StringComparison.Ordinal)
            || lower.Contains("piece", StringComparison.Ordinal)
            || lower.Contains("pieces", StringComparison.Ordinal);
        var hasRechange = lower.Contains("rechange", StringComparison.Ordinal)
            || lower.Contains("réchange", StringComparison.Ordinal);

        if (hasPiece && hasRechange)
        {
            return true;
        }

        if (lower.Contains("pièces détachées", StringComparison.Ordinal)
            || lower.Contains("pieces detachees", StringComparison.Ordinal)
            || lower.Contains("pieces détachées", StringComparison.Ordinal))
        {
            return true;
        }

        if (lower.Contains("spare part", StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    public bool IsAdminOrSuperAdminPost(string? employeePostFromDb)
    {
        var p = ToPolicyRole(employeePostFromDb);
        return p is "Admin" or "SuperAdmin";
    }
}
