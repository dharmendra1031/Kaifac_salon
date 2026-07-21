using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Persistence.Seeding;

public static class FoundationSeedIntegrityVerifier
{
    public static async Task VerifyAsync(
        KaifacSalonDbContext dbContext,
        FoundationSeedResult expected,
        CancellationToken cancellationToken = default)
    {
        var actual = new FoundationSeedCounts(
            Countries: await dbContext.CountryProfiles.CountAsync(cancellationToken),
            Languages: await dbContext.Languages.CountAsync(cancellationToken),
            Modules: await dbContext.ModuleCatalog.CountAsync(cancellationToken),
            ModuleDependencies: await dbContext.ModuleDependencies.CountAsync(cancellationToken),
            PaymentMethods: await dbContext.PaymentMethodCatalog.CountAsync(cancellationToken),
            Permissions: await dbContext.Permissions.CountAsync(cancellationToken),
            SettingDefinitions: await dbContext.SettingDefinitions.CountAsync(cancellationToken));

        EnsureExpectedCounts(expected, actual);

        var countries = await dbContext.CountryProfiles
            .AsNoTracking()
            .Select(item => new CountryRow(item.CountryCode, item.DefaultLanguageCode))
            .ToListAsync(cancellationToken);

        var countryCodes = countries
            .Select(item => item.CountryCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var languageCodes = (await dbContext.Languages
                .AsNoTracking()
                .Select(item => item.Code)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var moduleRows = await dbContext.ModuleCatalog
            .AsNoTracking()
            .Select(item => new ModuleRow(item.Id, item.Code))
            .ToListAsync(cancellationToken);

        var moduleCodes = moduleRows
            .Select(item => item.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var moduleCodeById = moduleRows.ToDictionary(item => item.Id, item => item.Code);

        var permissions = await dbContext.Permissions
            .AsNoTracking()
            .Select(item => new PermissionRow(item.Code, item.ModuleCode))
            .ToListAsync(cancellationToken);

        var permissionCodes = permissions
            .Select(item => item.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var invalidCountryLanguage = countries.FirstOrDefault(
            item => !languageCodes.Contains(item.DefaultLanguageCode));
        if (invalidCountryLanguage is not null)
        {
            throw new InvalidOperationException(
                $"Country '{invalidCountryLanguage.CountryCode}' references missing default language " +
                $"'{invalidCountryLanguage.DefaultLanguageCode}'.");
        }

        var invalidPermissionModule = permissions.FirstOrDefault(
            item => item.ModuleCode is not null && !moduleCodes.Contains(item.ModuleCode));
        if (invalidPermissionModule is not null)
        {
            throw new InvalidOperationException(
                $"Permission '{invalidPermissionModule.Code}' references missing module " +
                $"'{invalidPermissionModule.ModuleCode}'.");
        }

        var settingPermissions = await dbContext.SettingDefinitions
            .AsNoTracking()
            .Where(item => item.RequiredPermissionCode != null)
            .Select(item => new SettingPermissionRow(item.Key, item.RequiredPermissionCode!))
            .ToListAsync(cancellationToken);

        var missingSettingPermission = settingPermissions.FirstOrDefault(
            item => !permissionCodes.Contains(item.RequiredPermissionCode));
        if (missingSettingPermission is not null)
        {
            throw new InvalidOperationException(
                $"Setting '{missingSettingPermission.Key}' references missing permission " +
                $"'{missingSettingPermission.RequiredPermissionCode}'.");
        }

        var paymentMethods = await dbContext.PaymentMethodCatalog
            .AsNoTracking()
            .Select(item => new PaymentMethodRow(item.Code, item.SupportedCountryCodesJson))
            .ToListAsync(cancellationToken);

        foreach (var paymentMethod in paymentMethods)
        {
            if (string.IsNullOrWhiteSpace(paymentMethod.SupportedCountryCodesJson))
            {
                continue;
            }

            string[] supportedCountries;
            try
            {
                supportedCountries = JsonSerializer.Deserialize<string[]>(
                    paymentMethod.SupportedCountryCodesJson) ?? [];
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException(
                    $"Payment method '{paymentMethod.Code}' has invalid supported-country JSON.",
                    exception);
            }

            var unknownCountry = supportedCountries.FirstOrDefault(
                countryCode => !countryCodes.Contains(countryCode));
            if (unknownCountry is not null)
            {
                throw new InvalidOperationException(
                    $"Payment method '{paymentMethod.Code}' references missing country " +
                    $"'{unknownCountry}'.");
            }
        }

        var approvedPosMappings = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["CASH"] = ["IN", "KW"],
            ["CARD"] = ["IN", "KW"],
            ["UPI"] = ["IN"],
            ["WAMD"] = ["KW"]
        };
        foreach (var (methodCode, expectedCountries) in approvedPosMappings)
        {
            var method = paymentMethods.SingleOrDefault(item => item.Code == methodCode)
                ?? throw new InvalidOperationException($"Required POS payment method '{methodCode}' is missing.");
            var actualCountries = JsonSerializer.Deserialize<string[]>(method.SupportedCountryCodesJson ?? "[]") ?? [];
            if (!actualCountries.Order(StringComparer.Ordinal).SequenceEqual(expectedCountries.Order(StringComparer.Ordinal)))
                throw new InvalidOperationException($"Payment method '{methodCode}' has an unsupported country mapping.");
        }

        var dependencies = await dbContext.ModuleDependencies
            .AsNoTracking()
            .Select(item => new ModuleDependencyRow(item.ModuleId, item.DependsOnModuleId))
            .ToListAsync(cancellationToken);

        var selfDependency = dependencies.FirstOrDefault(
            item => item.ModuleId == item.DependsOnModuleId);
        if (selfDependency is not null)
        {
            throw new InvalidOperationException(
                $"Module '{moduleCodeById[selfDependency.ModuleId]}' cannot depend on itself.");
        }

        EnsureAcyclicModuleDependencies(dependencies, moduleCodeById);
    }

    private static void EnsureExpectedCounts(
        FoundationSeedResult expected,
        FoundationSeedCounts actual)
    {
        var mismatches = new List<string>();

        AddMismatch(mismatches, "countries", expected.Countries, actual.Countries);
        AddMismatch(mismatches, "languages", expected.Languages, actual.Languages);
        AddMismatch(mismatches, "modules", expected.Modules, actual.Modules);
        AddMismatch(
            mismatches,
            "module dependencies",
            expected.ModuleDependencies,
            actual.ModuleDependencies);
        AddMismatch(mismatches, "payment methods", expected.PaymentMethods, actual.PaymentMethods);
        AddMismatch(mismatches, "permissions", expected.Permissions, actual.Permissions);
        AddMismatch(
            mismatches,
            "setting definitions",
            expected.SettingDefinitions,
            actual.SettingDefinitions);

        if (mismatches.Count > 0)
        {
            throw new InvalidOperationException(
                "Foundation seed integrity verification failed: " + string.Join("; ", mismatches) + ". " +
                "This usually means a duplicate seed key, an obsolete catalog row, or an incomplete seed run.");
        }
    }

    private static void AddMismatch(
        ICollection<string> mismatches,
        string label,
        int expected,
        int actual)
    {
        if (expected != actual)
        {
            mismatches.Add($"{label} expected {expected}, actual {actual}");
        }
    }

    private static void EnsureAcyclicModuleDependencies(
        IReadOnlyCollection<ModuleDependencyRow> dependencies,
        IReadOnlyDictionary<Guid, string> moduleCodeById)
    {
        var graph = dependencies
            .GroupBy(item => item.ModuleId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.DependsOnModuleId).ToArray());

        var visiting = new HashSet<Guid>();
        var visited = new HashSet<Guid>();

        foreach (var moduleId in moduleCodeById.Keys)
        {
            Visit(moduleId, graph, moduleCodeById, visiting, visited);
        }
    }

    private static void Visit(
        Guid moduleId,
        IReadOnlyDictionary<Guid, Guid[]> graph,
        IReadOnlyDictionary<Guid, string> moduleCodeById,
        ISet<Guid> visiting,
        ISet<Guid> visited)
    {
        if (visited.Contains(moduleId))
        {
            return;
        }

        if (!visiting.Add(moduleId))
        {
            throw new InvalidOperationException(
                $"Circular module dependency detected at '{moduleCodeById[moduleId]}'.");
        }

        if (graph.TryGetValue(moduleId, out var dependencies))
        {
            foreach (var dependencyId in dependencies)
            {
                Visit(dependencyId, graph, moduleCodeById, visiting, visited);
            }
        }

        visiting.Remove(moduleId);
        visited.Add(moduleId);
    }

    private sealed record FoundationSeedCounts(
        int Countries,
        int Languages,
        int Modules,
        int ModuleDependencies,
        int PaymentMethods,
        int Permissions,
        int SettingDefinitions);

    private sealed record CountryRow(string CountryCode, string DefaultLanguageCode);
    private sealed record ModuleRow(Guid Id, string Code);
    private sealed record PermissionRow(string Code, string? ModuleCode);
    private sealed record SettingPermissionRow(string Key, string RequiredPermissionCode);
    private sealed record PaymentMethodRow(string Code, string? SupportedCountryCodesJson);
    private sealed record ModuleDependencyRow(Guid ModuleId, Guid DependsOnModuleId);
}
