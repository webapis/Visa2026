using Visa2026.DataImporter;
using Visa2026.DataImporter.Legacy.Visa2014;

// -----------------------------------------------------------------------
// Logging — writes timestamped entries to console AND a rolling log file.
// -----------------------------------------------------------------------
// -----------------------------------------------------------------------
// Configuration
// -----------------------------------------------------------------------
string ApiBaseUrl = Environment.GetEnvironmentVariable("ApiOptions__BaseUrl")
                 ?? Environment.GetEnvironmentVariable("API_BASE_URL")
                 ?? "https://localhost:5001";
const string UserName   = "Admin";
const string Password   = "";   // empty for default XAF Admin user

static bool HasArg(IEnumerable<string> args, string flag) =>
    args.Any(a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));

static string? GetOptionValue(IReadOnlyList<string> args, string optionName)
{
    for (int i = 0; i < args.Count; i++)
    {
        if (!string.Equals(args[i], optionName, StringComparison.OrdinalIgnoreCase))
            continue;

        if (i + 1 < args.Count && !args[i + 1].StartsWith('-'))
            return args[i + 1];
        return null;
    }
    return null;
}

static string? ResolveInputFile(string fileNameOrPath)
{
    var fromCatalog = YamlSeedCatalog.ResolveExistingSeedPath(fileNameOrPath, AppContext.BaseDirectory);
    if (fromCatalog != null)
        return fromCatalog;

    if (Path.IsPathRooted(fileNameOrPath))
        return File.Exists(fileNameOrPath) || Directory.Exists(fileNameOrPath) ? fileNameOrPath : null;

    var outputDirPath = Path.Combine(AppContext.BaseDirectory, fileNameOrPath);
    if (File.Exists(outputDirPath) || Directory.Exists(outputDirPath))
        return outputDirPath;

    return File.Exists(fileNameOrPath) || Directory.Exists(fileNameOrPath) ? fileNameOrPath : null;
}

static string? FindDataImporterContentRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null)
    {
        string candidate = Path.Combine(dir.FullName, "Visa2026.DataImporter");
        if (Directory.Exists(candidate))
            return candidate;

        if (File.Exists(Path.Combine(dir.FullName, "Visa2026.DataImporter.csproj")))
            return dir.FullName;

        dir = dir.Parent;
    }

    return null;
}

static ScenarioRunOptions? BuildScenarioRunOptions(IReadOnlyList<string> args)
{
    var options = new ScenarioRunOptions();

    for (int i = 0; i < args.Count; i++)
    {
        if (string.Equals(args[i], "--sync-scenario", StringComparison.OrdinalIgnoreCase))
        {
            if (i + 1 >= args.Count || args[i + 1].StartsWith('-'))
            {
                Log.Error("--sync-scenario requires a scenario name (e.g. InvitationEmployee).");
                return null;
            }
            options.SyncScenarioNames.Add(args[++i]);
            continue;
        }

        if (string.Equals(args[i], "--clear-scenario", StringComparison.OrdinalIgnoreCase))
        {
            if (i + 1 >= args.Count || args[i + 1].StartsWith('-'))
            {
                Log.Error("--clear-scenario requires a scenario name (e.g. InvitationEmployee).");
                return null;
            }
            options.ClearScenarioNames.Add(args[++i]);
        }
    }

    if (HasArg(args, "--sync"))
        options.SyncAllFlaggedInYaml = true;

    return options.HasTargetedRun ? options : null;
}

/// <summary>Seed path: DATA_YAML_PATH env, --import-yaml-only [path], first positional arg, or seed/scenarios.index.yaml.</summary>
static string ResolveYamlFileSpec(IReadOnlyList<string> args)
{
    var fromEnv = Environment.GetEnvironmentVariable("DATA_YAML_PATH");
    if (!string.IsNullOrWhiteSpace(fromEnv))
        return fromEnv.Trim();

    var fromFlag = GetOptionValue(args, "--import-yaml-only");
    if (!string.IsNullOrWhiteSpace(fromFlag))
        return fromFlag;

    // Skip values consumed by flags (e.g. --sync-scenario InvitationEmployee).
    var flagsWithValue = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "--import-yaml-only",
        "--sync-scenario",
        "--clear-scenario",
    };

    for (int i = 0; i < args.Count; i++)
    {
        var token = args[i];
        if (token.StartsWith('-'))
        {
            if (flagsWithValue.Contains(token) &&
                i + 1 < args.Count &&
                !args[i + 1].StartsWith('-'))
            {
                i++;
            }
            continue;
        }

        return token;
    }

    return YamlSeedCatalog.DefaultIndexRelativePath;
}

static IReadOnlyList<string> GetUnknownFlags(IReadOnlyList<string> args)
{
    var knownFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "--import-yaml-only",
        "--full",
        "--sync",
        "--sync-scenario",
        "--clear-scenario",
        "--dump-lookups",
        "--export-lookup-catalogs",
        "--export-seed",
        "--export-visa2014-preview",
        "--preflight-visa2014-lookups",
        "--verify-visa2014-mapping",
        "--catalog-only",
        "--skip-target-check",
        "--import-visa2014",
        "--generate-visa2014-tenant-catalogs",
        "--export-visa2014-application-profile-tenant-json",
        "--export-visa2014-application-profile-nested-template-preview",
        "--export-visa2014-application-profile-nested-template-tenant-json",
        "--export-visa2014-application-profile-approval-leg-version-matrix",
        "--expand-visa2014-id-map",
        "--rebuild-visa2014-id-maps",
        "--import-visa2014-files",
        "--cleanup-visa2014-education-documents",
        "--purge-visa2014-education-documents",
        "--purge-visa2014-address-of-residence",
        "--cleanup-visa2014-person-middlename",
        "--cleanup-visa2014-application-progress-seeds",
        "--patch-visa2014-application-migration-service",
        "--patch-visa2014-application-migration-service-inference",
        "--patch-visa2014-application-business-trip-case-summary",
        "--application-id-map",
        "--application-type",
        "--patch-visa2014-application-project-contract",
        "--patch-visa2014-application-profile",
        "--patch-visa2014-application-profile-nested-templates",
        "--correct-visa-application-types",
        "--correct-application-progress-ministry-legs",
        "--backfill-application-approval-leg-snapshots",
        "--correct-application-progress-order",
        "--correct-person-subcontractor",
        "--correct-person-relationship",
        "--correct-visa2014-family-member-education",
        "--person-id-map",
        "--correct-person-address-of-residence",
        "--correct-application-item-person-current",
        "--correct-application-item-application-parent",
        "--correct-application-type-composite",
        "--correct-visa-type",
        "--correct-application-visa-type",
        "--correct-visa2014-application-person-document-links",
        "--export-visa2014-actual-positions",
        "--apply-visa2014-actual-positions",
        "--auto-no-letters",
        "--file",
        "--property",
        "--id-map",
        "--entity",
        "--output",
        "--connection",
        "--max-rows",
        "--dry-run",
        "--api-base-url",
        "--user",
        "--password",
        "--id-map-output",
        "--no-wait",
        "--validate-seed",
        "--prune-seed",
        "--skip-visibility-preflight",
        "--verbose",
        "-v",
        "--help",
        "-h"
    };

    var unknown = new List<string>();
    for (int i = 0; i < args.Count; i++)
    {
        var token = args[i];
        if (!token.StartsWith('-'))
            continue;

        if (knownFlags.Contains(token))
        {
            // --import-yaml-only optionally accepts a value immediately after it.
            if (string.Equals(token, "--import-yaml-only", StringComparison.OrdinalIgnoreCase) &&
                i + 1 < args.Count &&
                !args[i + 1].StartsWith('-'))
            {
                i++;
            }
            else if ((string.Equals(token, "--sync-scenario", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--clear-scenario", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--entity", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--output", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--connection", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--max-rows", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--api-base-url", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--user", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--password", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--file", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--id-map-output", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--target-connection", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--legacy-source", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--application-id-map", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--application-type", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(token, "--batch-size", StringComparison.OrdinalIgnoreCase)) &&
                     i + 1 < args.Count &&
                     !args[i + 1].StartsWith('-'))
            {
                i++;
            }
            continue;
        }

        unknown.Add(token);
    }

    return unknown;
}

static void PrintHelp()
{
    Console.WriteLine("Visa2026.DataImporter");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --project Visa2026.DataImporter");
    Console.WriteLine("  dotnet Visa2026.DataImporter.dll [path-to.yaml]");
    Console.WriteLine();
    Console.WriteLine("Default (no flags): import seed/scenarios (index + fragments, bundled next to the executable).");
    Console.WriteLine("  Optional: pass seed/scenarios.index.yaml, a scenario file, legacy data.yaml, or set DATA_YAML_PATH.");
    Console.WriteLine("  Legacy alias: --import-yaml-only [path]");
    Console.WriteLine();
    Console.WriteLine("Scenario refresh (no full DB wipe):");
    Console.WriteLine("  --clear-scenario <Name>  Delete scenario rows from yaml, then POST fresh (recommended).");
    Console.WriteLine("  --sync-scenario <Name>   PATCH existing rows by natural keys (small edits only).");
    Console.WriteLine("  --sync                   PATCH every scenario with sync: true in seed YAML.");
    Console.WriteLine();
    Console.WriteLine("Modes:");
    Console.WriteLine("  --full");
    Console.WriteLine("      Legacy: seed index, else data.xlsx / employees.* / demo fallback.");
    Console.WriteLine();
    Console.WriteLine("Dev tools (no server):");
    Console.WriteLine("  --dump-lookups              Legacy: generate a markdown dump from lookup.xlsm.");
    Console.WriteLine("  --export-lookup-catalogs    Export lookup.xlsm → Module/LookupCatalogs/*.json");
    Console.WriteLine("  --export-seed               Split legacy data.yaml → seed/scenarios/ (one-time migration).");
    Console.WriteLine("  --export-visa2014-preview   Legacy SQL → Excel preview (requires --entity …|Application|ApplicationProfileCatalog|ApplicationItem|…).");
    Console.WriteLine("      Options: --entity Person|Passport|Visa|Education|EmployeePositionHistory|WorkPermit|WorkPermitItem|Application|ApplicationItem|ApplicationProfileInstanceProgress|ProjectContractMinistryLeg [--legacy-source calik-energi|gap-insaat] [--output path.xlsx]");
    Console.WriteLine("                [--connection conn] [--max-rows N]");
    Console.WriteLine("  --export-visa2014-import-gaps  Target-aware Excel of unresolved import rows (manual review; not exclusions).");
    Console.WriteLine("      Options: --entity AddressOfResidence --inprocess --target-connection conn [--legacy-source calik-energi-onprem-demo]");
    Console.WriteLine("  --preflight-visa2014-lookups  Audit live lookups → translate → verify target catalogs (gate before full Import).");
    Console.WriteLine("  --verify-visa2014-mapping   Post-import expected vs actual (Application|ApplicationProfileInstanceProgress; --entity --tier --sample/--full --report/--report-html).");
    Console.WriteLine("      Options: [--legacy-source …] [--target-connection conn] [--catalog-only] [--skip-target-check]");
    Console.WriteLine("                [--entity Person,AddressOfResidence,…] [--max-rows N] [--output report.json]");
    Console.WriteLine("                [--person-id-map path] [--address-id-map path] [--output path.xlsx] [--max-rows N]");
    Console.WriteLine("  --rebuild-visa2014-geography-db  Build reference SQLite DB of Turkmenistan regions/cities for import conflict resolution.");
    Console.WriteLine("      Options: [--output path\\turkmenistan-geography.db] [--verbose]");
    Console.WriteLine("  --generate-visa2014-tenant-catalogs  VISA2015 → tenant project-contract + approval-leg-profile JSON (order.yaml steps).");
    Console.WriteLine("  --export-visa2014-application-profile-tenant-json  Wave 1: legacy → application-profile.calik-energi.json (after Excel sign-off).");
    Console.WriteLine("      Options: [--legacy-source calik-energi|calik-energi-local-pg] [--output path.json] [--max-rows N]");
    Console.WriteLine("  --export-visa2014-application-profile-nested-template-preview  Wave 3: target DB → nested-template Excel proposal.");
    Console.WriteLine("      Options: --target-connection conn [--output path.xlsx]");
    Console.WriteLine("  --export-visa2014-application-profile-nested-template-tenant-json  Wave 3: target DB → nested-template tenant JSON.");
    Console.WriteLine("  --export-visa2014-application-profile-approval-leg-version-matrix  Phase A: VISA2015 → approval-leg version frequency + seed JSON.");
    Console.WriteLine("      Options: [--legacy-source calik-energi] [--output path.json] [--matrix-report path.md] [--max-rows N]");
    Console.WriteLine("      Options: --target-connection conn [--output path.json]");
    Console.WriteLine("      Options: [--legacy-source calik-energi|calik-energi-onprem-staging] [--connection conn] [--force]");
    Console.WriteLine("  --import-visa2014           Legacy SQL → Visa2026 headless ObjectSpace (requires --inprocess).");
    Console.WriteLine("      --entity Person|Passport|Visa|Education|TravelHistory|EmployeePositionHistory|EmployeeSalary|AddressOfResidence|Application|ApplicationProfileInstancePerson|ApplicationItem|ApplicationProfileInstanceProgress|WorkPermit|WorkPermitItem|Invitation|InvitationItem|Rejection|RejectionItem");
    Console.WriteLine("      Options: --entity Person|Passport|... [--legacy-source calik-energi] [--inprocess] [--target-connection conn]");
    Console.WriteLine("                [--max-rows N] [--application-type App_Inv] [--dry-run] [--batch-size N] [--parallelism N] [--id-map-output path.json] [--no-wait]");
    Console.WriteLine("                --parallelism: worker count for Application/ApplicationItem/ApplicationProfileInstanceProgress (default 4; headless only)");
    Console.WriteLine("                [--supplement-permit-positions]  EmployeePositionHistory: import soft-deleted WH referenced by WorkPermit");
    Console.WriteLine("                [--supplement-permit-persons]  Person: import soft-deleted Person referenced by active WorkPermit (IsArchived)");
    Console.WriteLine("                [--supplement-permit-passports]  Passport: import Passport rows referenced by active WorkPermit");
    Console.WriteLine("                [--skip-children-of-existing-persons]  Catch-up: skip passport, education, position, address, salary, photo, and scans for a person already on the target");
    Console.WriteLine("  --import-visa2014-files     Legacy SQL blobs → headless ObjectSpace (requires --inprocess + scalar id-map).");
    Console.WriteLine("      Options: --entity Person|Passport|Visa|Education|MedicalRecord --property Photo|PassportDocument|...");
    Console.WriteLine("                --inprocess --target-connection conn [--legacy-source calik-energi] [--id-map path.json]");
    Console.WriteLine("                [--skip-children-of-existing-persons]  Skip photo and scans for a person already on the target");
    Console.WriteLine("                [--replace-changed-photos]  One-time: replace Person.Photo when the legacy crop differs (active employees/family)");
    Console.WriteLine("                [--max-rows N] [--dry-run] [--batch-size N]");
    Console.WriteLine("  --cleanup-visa2014-education-documents  DELETE duplicate EducationDocument rows + rename FileData to diploma-*.");
    Console.WriteLine("  --purge-visa2014-education-documents    DELETE ALL EducationDocument rows + clear id-map.");
    Console.WriteLine("      Options: [--legacy-source calik-energi|gap-insaat] [--target-connection conn] [--document-id-map-output path.json]");
    Console.WriteLine("                [--dry-run] [--api-base-url url] [--no-wait]");
    Console.WriteLine("  --purge-visa2014-address-of-residence   DELETE ALL AddressOfResidence rows + clear id-map.");
    Console.WriteLine("      Options: [--legacy-source calik-energi|gap-insaat] [--target-connection conn] [--id-map-output path.json]");
    Console.WriteLine("                [--dry-run] [--api-base-url url] [--no-wait]");
    Console.WriteLine("  --cleanup-visa2014-person-middlename     Move employee Person.MiddleName (legacy position title) to");
    Console.WriteLine("                                           current EmployeePositionHistory.ActualPosition, then clear MiddleName.");
    Console.WriteLine("      Options: [--dry-run] [--api-base-url url] [--user Admin] [--password pwd] [--no-wait] [--verbose]");
    Console.WriteLine("  --cleanup-visa2014-application-progress-seeds  DELETE auto-seeded ApplicationProfileInstanceProgress rows");
    Console.WriteLine("  --patch-visa2014-application-migration-service PATCH Application.MigrationService on imported apps");
    Console.WriteLine("      (DepartmentForRegistration FK mapping — approved lookup-translations)");
    Console.WriteLine("      Options: [--legacy-source calik-energi] [--application-id-map path.json]");
    Console.WriteLine("                [--dry-run] [--api-base-url url] [--no-wait] [--verbose]");
    Console.WriteLine("  --patch-visa2014-application-migration-service-inference  Second-pass PATCH for App_Reg_Check_In");
    Console.WriteLine("           with null legacy dept — infer MigrationService from person address (approved preview).");
    Console.WriteLine("      Options: [--legacy-source calik-energi] [--inference-rules path.yaml] [--application-id-map path.json]");
    Console.WriteLine("                [--dry-run] [--force] [--api-base-url url] [--no-wait] [--verbose]");
    Console.WriteLine("  --patch-visa2014-application-business-trip-case-summary  PATCH From*/To* geo + BT destination (BT + check-in/out internal)");
    Console.WriteLine("      Options: [--legacy-source calik-energi-local-pg] [--application-type App_Business_Trip_Departure]");
    Console.WriteLine("                [--inprocess] [--target-connection conn] [--dry-run] [--verbose]");
    Console.WriteLine("  --patch-visa2014-application-project-contract  PATCH Application.ProjectContract (ShowProjectContract types)");
    Console.WriteLine("  --patch-visa2014-application-profile  PATCH Application.ApplicationProfile from legacy ApplicationType (Wave 2; --target-connection, --dry-run, --skip-report path)");
    Console.WriteLine("  --patch-visa2014-application-profile-nested-templates  PATCH ApplicationProfile.NestedTemplates from tenant JSON (Wave 3; --target-connection, --dry-run)");
    Console.WriteLine("  --correct-visa-application-types  Retype App_Visa_Ext→708, FM via-ministry + progress regen (--legacy-source, --dry-run)");
    Console.WriteLine("  --correct-application-progress-ministry-legs  Regenerate progress for via-ministry apps missing ministry legs (profile/snapshot leg count; --legacy-source, --dry-run)");
    Console.WriteLine("  --backfill-application-approval-leg-snapshots  Fill instance snapshots + version name from ApprovalLegProfile / profile Default (Ministrlik; no progress delete; --target-connection, --dry-run)");
    Console.WriteLine("  --correct-application-progress-order  Recompute ApplicationProfileInstanceProgress.Order from workflow sequence (all apps; --target-connection, --dry-run)");
    Console.WriteLine("  --correct-person-subcontractor  Patch Person.Subcontractor from legacy IDNumber / Tasaron (--legacy-source, --dry-run)");
    Console.WriteLine("  --correct-person-relationship  Patch Person.Relationship from legacy FamilyMemberRelation (--legacy-source, --dry-run)");
    Console.WriteLine("  --correct-visa2014-family-member-education  Force adult FM Education to Orta / Orta mekdep / Orta bilim (--legacy-source, --person-id-map, --dry-run)");
    Console.WriteLine("  --correct-person-address-of-residence  Backfill Person AddressOfResidence from PIA + patch ApplicationItem (--legacy-source, --dry-run)");
    Console.WriteLine("  --correct-application-item-person-current  Backfill ApplicationItem CurrentEducation/CurrentSalary/CurrentWorkPermitItem from Person (--dry-run)");
    Console.WriteLine("  --correct-application-item-application-parent  Reparent ApplicationItems after ApplicationProfileInstance id-map rebuild (--legacy-source, --dry-run)");
    Console.WriteLine("  --correct-application-type-composite  Retype Application.ApplicationType from legacy SubType enum (--legacy-source, --dry-run)");
    Console.WriteLine("  --correct-visa-type  Patch Visa.VisaType from legacy TypeOfVisaL:mgCode (--legacy-source, --dry-run)");
    Console.WriteLine("  --correct-application-visa-type  Infer Application.VisaType from ApplicationType.Name; clear hidden Period/Category and non-inferred Type (--target-connection, --dry-run)");
    Console.WriteLine("  --correct-visa2014-application-person-document-links  Pin PIA Passport/Visa/WorkPermitItem and profile-required Education/Position/Address ResolvedLinks. TravelHistory: Registration profiles only via SQL backfill. WorkDuty: placeholder Description Ýok when legacy has no row (--legacy-source, --dry-run, --epa-roster-backfill-only, --travel-roster-backfill-only)");
    Console.WriteLine("           from legacy Application.Contract or linked Person.Contract (identity pass-through).");
    Console.WriteLine("      Options: [--legacy-source calik-energi] [--application-id-map path.json]");
    Console.WriteLine("                [--dry-run] [--api-base-url url] [--no-wait] [--verbose]");
    Console.WriteLine("  --export-visa2014-actual-positions       Export distinct ActualPosition values + usage counts to an editable CSV.");
    Console.WriteLine("                                           Mark non-titles in the SetToDash column, then run --apply-visa2014-actual-positions.");
    Console.WriteLine("      Options: [--file path.csv] [--api-base-url url] [--no-wait] [--verbose]");
    Console.WriteLine("  --apply-visa2014-actual-positions        Repoint non-title ActualPosition rows' history to '-' and delete them.");
    Console.WriteLine("      Options: [--auto-no-letters] [--file path.csv] [--dry-run] [--api-base-url url] [--no-wait] [--verbose]");
    Console.WriteLine("               --auto-no-letters selects values with no alphabetic letter (numeric codes, dashes, dots).");
    Console.WriteLine("  --validate-seed [path]      Report obsolete/hidden columns vs ApplicationType Show* flags.");
    Console.WriteLine("  --prune-seed [path]         Same as --validate-seed and rewrite scenario yaml on disk.");
    Console.WriteLine();
    Console.WriteLine("Safety checks:");
    Console.WriteLine("  --skip-visibility-preflight Skip seed visibility check against live ApplicationType rows.");
    Console.WriteLine();
    Console.WriteLine("Other options:");
    Console.WriteLine("  --verbose, -v       Enable verbose payload logging.");
    Console.WriteLine("  --help, -h          Show this help message.");
    Console.WriteLine();
    Console.WriteLine("Recommended flow:");
    Console.WriteLine("  1) Start Visa2026.Blazor.Server (lookup catalogs sync via ModuleUpdater on startup).");
    Console.WriteLine("  2) dotnet run --project Visa2026.DataImporter");
    Console.WriteLine();
    Console.WriteLine("Notes:");
    Console.WriteLine("  - Start Visa2026.Blazor.Server before import runs.");
}

Log.Init();
Log.Phase("Visa2026 Data Importer starting");
Log.Info($"Working directory: {Directory.GetCurrentDirectory()}");

if (HasArg(args, "--validate-seed") || HasArg(args, "--prune-seed"))
{
    bool persist = HasArg(args, "--prune-seed");
    string? seedSpec = GetOptionValue(args, "--prune-seed") ?? GetOptionValue(args, "--validate-seed");
    string seedPath = YamlSeedCatalog.ResolveExistingSeedPath(seedSpec)
                      ?? ResolveInputFile(YamlSeedCatalog.DefaultIndexRelativePath)
                      ?? YamlSeedCatalog.DefaultIndexRelativePath;

    Log.Phase(persist ? "Prune seed scenarios" : "Validate seed scenarios");
    int errors = SeedScenarioValidator.ValidateAll(seedPath, persistPruned: persist, quiet: false);
    Log.Close();
    Environment.ExitCode = errors > 0 ? 1 : 0;
    return;
}

if (HasArg(args, "--export-seed"))
{
    Log.Phase("Export seed layout — server not required");
    string? monolithic = null;
    if (FindDataImporterContentRoot() is string projectDir)
    {
        string inProject = Path.Combine(projectDir, YamlSeedCatalog.LegacyMonolithicFileName);
        if (File.Exists(inProject))
            monolithic = inProject;
    }

    monolithic ??= ResolveInputFile(YamlSeedCatalog.LegacyMonolithicFileName);

    if (monolithic == null)
    {
        Log.Error($"Legacy {YamlSeedCatalog.LegacyMonolithicFileName} not found — nothing to export.");
        Log.Close();
        return;
    }

    string seedRoot = FindDataImporterContentRoot() is string dir
        ? Path.Combine(dir, "seed")
        : Path.Combine(AppContext.BaseDirectory, "seed");

    Log.Info($"Source: {Path.GetFullPath(monolithic)}");
    Log.Info($"Output: {Path.GetFullPath(seedRoot)}");
    YamlSeedCatalog.ExportMonolithicToSeedLayout(monolithic, seedRoot);
    Log.Ok($"Exported scenarios to {Path.GetFullPath(seedRoot)}.");
    Log.Close();
    return;
}

if (HasArg(args, "--export-lookup-catalogs"))
{
    Log.Phase("Export lookup catalogs — server not required");
    var lookupPath = ResolveInputFile("lookup.xlsm");
    if (lookupPath == null)
    {
        Log.Error("lookup.xlsm not found.");
        Log.Close();
        return;
    }

    var solutionRoot = LookupDumper.FindSolutionRoot(AppContext.BaseDirectory);
    var outDir = solutionRoot != null
        ? Path.Combine(solutionRoot, "Visa2026.Module", "DatabaseUpdate", "LookupCatalogs")
        : Path.Combine("Visa2026.Module", "DatabaseUpdate", "LookupCatalogs");

    Log.Info($"Source: {Path.GetFullPath(lookupPath)}");
    Log.Info($"Output: {Path.GetFullPath(outDir)}");
    LookupCatalogExporter.Export(lookupPath, outDir);
    Log.Ok("Lookup catalog JSON export complete.");
    Log.Close();
    return;
}

if (HasArg(args, "--export-visa2014-preview"))
{
    Log.Phase("VISA2014 Excel preview export — server not required");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = Visa2014PreviewExportCommand.Run(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--export-visa2014-import-gaps"))
{
    Log.Phase("VISA2014 import-gap Excel preview (lookup failures for manual review)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ImportGapPreviewCommand.RunAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--preflight-visa2014-lookups"))
{
    Log.Phase("VISA2014 lookup preflight (audit → translate → target map)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = Visa2014LookupPreflightCommand.Run(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--verify-visa2014-mapping"))
{
    Log.Phase("VISA2014 mapping verify");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014MappingVerifyCommand.RunAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--rebuild-visa2014-geography-db"))
{
    Log.Phase("Rebuild Turkmenistan geography reference SQLite DB");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    try
    {
        var output = GetOptionValue(args, "--output");
        Visa2014TurkmenistanGeographyDbBuilder.Rebuild(output, isVerbose);
        Log.Close();
        Environment.ExitCode = 0;
    }
    catch (Exception ex)
    {
        Log.Error(ex.Message);
        Log.Close();
        Environment.ExitCode = 1;
    }
    return;
}

if (HasArg(args, "--expand-visa2014-id-map"))
{
    Log.Phase("VISA2014 id-map expand");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ImportCommand.RunExpandIdMapAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--rebuild-visa2014-id-maps"))
{
    Log.Phase("VISA2014 id-map rebuild from target");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014TargetIdMapRebuild.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--export-visa2014-application-profile-tenant-json"))
{
    Log.Phase("VISA2014 ApplicationProfile tenant JSON export (Wave 1)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = Visa2014ApplicationProfileTenantCatalogExportCommand.Run(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--export-visa2014-application-profile-nested-template-preview"))
{
    Log.Phase("VISA2014 ApplicationProfile nested templates preview (Wave 3)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = Visa2014ApplicationProfileNestedTemplateExportCommand.RunPreview(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--export-visa2014-application-profile-nested-template-tenant-json"))
{
    Log.Phase("VISA2014 ApplicationProfile nested templates tenant JSON (Wave 3)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = Visa2014ApplicationProfileNestedTemplateExportCommand.RunTenantJson(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--export-visa2014-application-profile-approval-leg-version-matrix"))
{
    Log.Phase("VISA2014 ApplicationProfile approval-leg version matrix (Phase A)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = Visa2014ApplicationProfileApprovalLegVersionMatrixCommand.Run(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--generate-visa2014-tenant-catalogs"))
{
    Log.Phase("VISA2014 tenant catalog generation");
    var dataImporterRoot = Visa2014ContentRoot.FindDataImporterRoot();
    if (dataImporterRoot == null)
    {
        Log.Error("Could not locate Visa2026.DataImporter content root.");
        Log.Close();
        Environment.ExitCode = 1;
        return;
    }

    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = Visa2014TenantCatalogGenerationCommand.Run(dataImporterRoot, args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--import-visa2014"))
{
    Log.Phase("VISA2014 OData import");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    bool isDryRun = HasArg(args, "--dry-run");
    int exitCode = await Visa2014ImportCommand.RunAsync(args, isVerbose);
    Log.Close();
    if (exitCode == 0 && !isDryRun && !HasArg(args, "--skip-import-log-cleanup"))
        Visa2014ImportTrackingLogCleanup.ClearDataImporterSessionLogs(AppContext.BaseDirectory);
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--import-visa2014-files"))
{
    Log.Phase("VISA2014 file import");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014FilesImportCommand.RunAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--cleanup-visa2014-education-documents"))
{
    Log.Phase("VISA2014 EducationDocument cleanup");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014EducationDocumentCleanup.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--purge-visa2014-education-documents"))
{
    Log.Phase("VISA2014 EducationDocument purge");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014EducationDocumentPurge.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--purge-visa2014-address-of-residence"))
{
    Log.Phase("VISA2014 AddressOfResidence purge");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014AddressOfResidencePurge.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--cleanup-visa2014-person-middlename"))
{
    Log.Phase("VISA2014 Person.MiddleName -> ActualPosition cleanup");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014PersonMiddleNameToActualPositionCleanup.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--cleanup-visa2014-application-progress-seeds"))
{
    Log.Phase("VISA2014 ApplicationProfileInstanceProgress seed cleanup");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationProfileInstanceProgressSeedCleanup.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--patch-visa2014-application-migration-service"))
{
    Log.Phase("VISA2014 Application.MigrationService PATCH");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationMigrationServicePatch.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--patch-visa2014-application-migration-service-inference"))
{
    Log.Phase("VISA2014 Application.MigrationService inference PATCH");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationMigrationServiceInferencePatch.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--patch-visa2014-application-business-trip-case-summary"))
{
    Log.Phase("VISA2014 ApplicationProfileInstance business-trip case-summary PATCH");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationBusinessTripCaseSummaryPatch.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--patch-visa2014-application-project-contract"))
{
    Log.Phase("VISA2014 Application.ProjectContract PATCH");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationProjectContractPatch.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--patch-visa2014-application-profile"))
{
    Log.Phase("VISA2014 Application.ApplicationProfile PATCH (Wave 2)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationProfilePatch.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--patch-visa2014-application-profile-nested-templates"))
{
    Log.Phase("VISA2014 ApplicationProfile nested templates PATCH (Wave 3)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationProfileNestedTemplatePatch.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-visa-application-types"))
{
    Log.Phase("VISA2014 ApplicationProfileInstance type route correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationTypeRouteCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-application-progress-ministry-legs"))
{
    Log.Phase("VISA2014 ApplicationProfileInstanceProgress ministry-leg correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationProfileInstanceProgressMinistryLegCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--backfill-application-approval-leg-snapshots"))
{
    Log.Phase("VISA2014 ApplicationProfileInstance ApprovalLegSnapshot backfill (Ministrlik)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationProfileInstanceApprovalLegSnapshotBackfill.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-application-progress-order"))
{
    Log.Phase("VISA2014 ApplicationProfileInstanceProgress workflow order correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationProfileInstanceProgressOrderCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-person-subcontractor"))
{
    Log.Phase("VISA2014 Person Subcontractor correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014PersonSubcontractorCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-person-relationship"))
{
    Log.Phase("VISA2014 Person Relationship correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014PersonRelationshipCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-visa2014-family-member-education"))
{
    Log.Phase("VISA2014 family-member Education correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014FamilyMemberEducationCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-person-address-of-residence"))
{
    Log.Phase("VISA2014 Person/ApplicationItem AddressOfResidence (PIA) correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014PersonAddressOfResidenceFromPiaCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-application-item-person-current"))
{
    Log.Phase("VISA2014 ApplicationItem person-current correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationItemPersonCurrentCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-application-item-application-parent"))
{
    Log.Phase("VISA2014 ApplicationItem ApplicationProfileInstance parent correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationItemApplicationParentCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-application-type-composite"))
{
    Log.Phase("VISA2014 ApplicationProfileInstance ApplicationType composite correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationTypeCompositeCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-visa-type"))
{
    Log.Phase("VISA2014 Visa VisaType correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014VisaTypeCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-visa2014-movement-permit-location"))
{
    Log.Phase("VISA2014 App_Additional_WP_location MovementPermitLocation backfill");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationMovementPermitLocationCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-visa2014-issuing-application-item")
    || HasArg(args, "--correct-visa2014-issuing-application-profile-instance"))
{
    Log.Phase("VISA2014 Visa IssuingApplicationProfileInstance correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014VisaIssuingApplicationProfileInstanceCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-visa2014-invitation-item"))
{
    Log.Phase("VISA2014 Visa InvitationItem correction (Path B)");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014VisaInvitationItemCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-visa2014-existing-item-links"))
{
    Log.Phase("VISA2014 existing WorkPermitItem/InvitationItem → ApplicationProfileInstance M2M");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ExistingItemLinkCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-application-visa-type"))
{
    Log.Phase("VISA2014 ApplicationProfileInstance VisaType inference correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationVisaTypeCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--correct-visa2014-application-person-document-links"))
{
    Log.Phase("VISA2014 ApplicationProfileInstancePerson document-link correction");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationPersonDocumentLinkCorrection.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--patch-visa2014-application-approval-leg-profile"))
{
    Log.Phase("VISA2014 Application.ApprovalLegProfile PATCH");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ApplicationApprovalLegProfilePatch.RunCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--export-visa2014-actual-positions"))
{
    Log.Phase("VISA2014 ActualPosition review export");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ActualPositionReview.RunExportCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

if (HasArg(args, "--apply-visa2014-actual-positions"))
{
    Log.Phase("VISA2014 ActualPosition cleanup apply");
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    int exitCode = await Visa2014ActualPositionReview.RunApplyCommandAsync(args, isVerbose);
    Log.Close();
    Environment.ExitCode = exitCode;
    return;
}

Log.Info($"Target: {ApiBaseUrl}  User: {UserName}");

try
{
    // -----------------------------------------------------------------------
    // Set up client, wait for server, then authenticate
    // -----------------------------------------------------------------------
    var api = new ApiClient(ApiBaseUrl, UserName, Password);
    bool isVerbose = HasArg(args, "--verbose") || HasArg(args, "-v");
    api.Verbose = isVerbose;
    if(isVerbose) Log.Info("Verbose logging is enabled.");

    bool dumpLookupsMode = HasArg(args, "--dump-lookups");
    bool showHelp = HasArg(args, "--help") || HasArg(args, "-h");
    bool fullModeRequested = HasArg(args, "--full");
    bool legacyYamlFlag = HasArg(args, "--import-yaml-only");
    string yamlFileSpec = ResolveYamlFileSpec(args);
    var unknownFlags = GetUnknownFlags(args);

    var removedFlags = args
        .Where(a => a.StartsWith('-') &&
            (string.Equals(a, "--seed-lookups-only", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(a, "--sync-positions", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(a, "--delete-missing", StringComparison.OrdinalIgnoreCase)))
        .ToList();
    if (removedFlags.Count > 0)
    {
        Log.Error($"Removed option(s): {string.Join(", ", removedFlags)}.");
        Log.Error("Lookup catalogs sync on Visa2026.Blazor.Server startup (LookupCatalogSyncUpdater). See docs/LOOKUP_SEEDING.md.");
        return;
    }

    if (showHelp)
    {
        PrintHelp();
        return;
    }

    if (unknownFlags.Count > 0)
    {
        Log.Error($"Unknown argument(s): {string.Join(", ", unknownFlags)}");
        Log.Error("Use --help to see available options.");
        Console.WriteLine();
        PrintHelp();
        return;
    }

    var runOptions = BuildScenarioRunOptions(args);
    if (runOptions == null && (args.Any(a => string.Equals(a, "--sync-scenario", StringComparison.OrdinalIgnoreCase))
        || args.Any(a => string.Equals(a, "--clear-scenario", StringComparison.OrdinalIgnoreCase))))
        return;

    if (legacyYamlFlag && fullModeRequested)
    {
        Log.Error("Conflicting mode flags: --import-yaml-only cannot be combined with --full.");
        return;
    }

    var runMode = fullModeRequested ? "full" : "import-yaml";
    bool yamlImportMode = !fullModeRequested;
    Log.Info($"Run mode: {runMode}");
    if (yamlImportMode)
        Log.Info($"YAML file: {yamlFileSpec}");
    if (runOptions != null)
    {
        if (runOptions.ClearScenarioNames.Count > 0)
            Log.Info($"Clear + re-import: {string.Join(", ", runOptions.ClearScenarioNames)}");
        if (runOptions.SyncAllFlaggedInYaml)
            Log.Info("Sync: all scenarios marked sync: true in yaml.");
        if (runOptions.SyncScenarioNames.Count > 0)
            Log.Info($"Sync scenarios: {string.Join(", ", runOptions.SyncScenarioNames)}");
    }

    // -----------------------------------------------------------------------
    // --dump-lookups: read lookup.xlsm and write a markdown dump (no server needed)
    // -----------------------------------------------------------------------
    if (dumpLookupsMode)
    {
        Log.Phase("Dump Lookups mode — server connection not required");
        const string lookupFile = "lookup.xlsm";

        // lookup.xlsm is copied to the bin output dir by the build.
        // When running via 'dotnet run', working dir is the solution root, so check bin dir first.
        var lookupPath = File.Exists(Path.Combine(AppContext.BaseDirectory, lookupFile))
            ? Path.Combine(AppContext.BaseDirectory, lookupFile)
            : File.Exists(lookupFile) ? lookupFile : null;

        if (lookupPath == null)
        {
            Log.Error($"'{lookupFile}' not found in output directory or working directory.");
            Log.Error($"Output dir checked: {AppContext.BaseDirectory}");
        }
        else
        {
            Log.Info($"Using lookup file: {Path.GetFullPath(lookupPath)}");
            var solutionRoot = LookupDumper.FindSolutionRoot(AppContext.BaseDirectory);
            var outputFile = solutionRoot != null
                ? Path.Combine(solutionRoot, "lookup-dump.md")
                : "lookup-dump.md";

            if (solutionRoot != null) Log.Info($"Solution root found: {solutionRoot}");
            else Log.Warn("Solution root not found — writing lookup-dump.md to working directory.");

            await LookupDumper.DumpAsync(lookupPath, outputFile);
            Log.Ok($"Done. '{outputFile}' is ready for reference.");
        }
        Log.Close();
        return;
    }

    try
    {
        Log.Step("Waiting for server to become ready (max 300s, poll every 2s)...");
        await api.WaitForServerAsync(maxWaitSeconds: 300, pollIntervalSeconds: 2);
        Log.Ok("Server is ready.");

        Log.Step($"Authenticating as '{UserName}'...");
        await api.LoginAsync();
        Log.Ok("Authentication successful.");
    }
    catch (TimeoutException ex)
    {
        Log.Error($"Server did not become ready in time: {ex.Message}");
        Log.Error("Make sure Visa2026.Blazor.Server is running and try again.");
        return;
    }
    catch (HttpRequestException ex)
    {
        Log.Error($"Could not connect to {ApiBaseUrl}");
        Log.Error($"Details: {ex.Message}");
        Log.Error("Make sure Visa2026.Blazor.Server is running and try again.");
        return;
    }

    // -----------------------------------------------------------------------
    // Run import orchestration
    // -----------------------------------------------------------------------
    var sw = System.Diagnostics.Stopwatch.StartNew();

    try
    {
        Log.Phase($"Starting '{runMode}' import orchestration");

        BaseImporter<object>.ClearLookupCache();
        Log.Info("Lookup cache cleared.");

        // ===================================================================
        #region Phase 1 — Initialize Importers
        // ===================================================================
        Log.Phase("Phase 1: Initializing importers");
        var organizationImporter     = new OrganizationSingletonImporter(api);
        var projectContractImporter  = new ProjectContractImporter(api);
        var personImporter           = new PersonImporter(api);
        var passportImporter         = new PassportImporter(api);
        var educationImporter        = new EducationImporter(api);
        var historyImporter          = new EmployeePositionHistoryImporter(api);
        var medicalRecordImporter    = new MedicalRecordImporter(api);
        var applicationImporter      = new ApplicationImporter(api);
        var appItemImporter          = new ApplicationItemImporter(api);
        var appProgressImporter      = new ApplicationProfileInstanceProgressImporter(api);
        var invitationImporter       = new InvitationImporter(api);
        var invitationItemImporter   = new InvitationItemImporter(api);
        var workPermitImporter       = new WorkPermitImporter(api);
        var workPermitItemImporter   = new WorkPermitItemImporter(api);
        var visaImporter             = new VisaImporter(api);
        var rejectionImporter        = new RejectionImporter(api);
        var rejectionItemImporter    = new RejectionItemImporter(api);
        var travelHistoryImporter    = new TravelHistoryImporter(api);
        var lodgingImporter          = new LodgingImporter(api);
        var addressImporter          = new AddressOfResidenceImporter(api);
        var cityImporter             = new CityImporter(api);
        Log.Ok("Phase 1 complete — all importers ready.");
        #endregion

        // ===================================================================
        #region Phase 2 — Fetch Prerequisite Lookup Data
        // ===================================================================
        Log.Phase("Phase 2: Fetching prerequisite lookup data");

        static async Task<TLookup?> SafeQuery<TLookup>(ApiClient client, string entity) where TLookup : class
        {
            try
            {
                var results = await client.QueryAsync<TLookup>(entity, "$top=1");
                var item = results.FirstOrDefault();
                if (item == null)
                    Log.Warn($"  No records in '{entity}' — seed this table first.");
                else
                    Log.Ok($"  {entity}");
                return item;
            }
            catch (Exception ex)
            {
                Log.Error($"  FAILED querying '{entity}': {ex.Message}");
                return null;
            }
        }

        static async Task<TLookup?> SafeLookup<TLookup>(ApiClient client, string entity, string value, bool byCode = true) where TLookup : class
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            string field = byCode ? "Code" : "Name";
            try
            {
                var results = await client.QueryAsync<TLookup>(entity, $"$filter={field} eq '{value}'&$top=1");
                return results.FirstOrDefault();
            }
            catch (Exception ex)
            {
                Log.Error($"  FAILED lookup {entity} where {field}='{value}': {ex.Message}");
                return null;
            }
        }

        var country        = await SafeQuery<Country>(api, "Country");
        var gender         = await SafeQuery<Gender>(api, "Gender");
        var position       = await SafeQuery<Position>(api, "Position");
        var department     = await SafeQuery<Department>(api, "Department");
        var duration       = await SafeQuery<ValidityDuration>(api, "ValidityDuration");
        var maritalStatus  = await SafeQuery<MaritalStatus>(api, "MaritalStatus");
        var passportType   = await SafeQuery<PassportType>(api, "PassportType");
        var eduLevel       = await SafeQuery<EducationLevel>(api, "EducationLevel");
        var eduInstitution = await SafeQuery<EducationInstitution>(api, "EducationInstitution");
        var specialty      = await SafeQuery<Specialty>(api, "Specialty");
        var appType        = await SafeQuery<ApplicationType>(api, "ApplicationType");
        var appState       = await SafeQuery<ApplicationState>(api, "ApplicationState");
        var appLocation    = await SafeQuery<ApplicationLocation>(api, "ApplicationLocation");
        var visaType       = await SafeQuery<VisaType>(api, "VisaType");
        var visaCategory   = await SafeQuery<VisaCategory>(api, "VisaCategory");
        var visaIssuedPlace = await SafeQuery<VisaIssuedPlace>(api, "VisaIssuedPlace");
        var region         = await SafeQuery<Region>(api, "Region");

        // appType and eduLevel are not in the seed file — warn but don't abort
        if (appType == null)
            Log.Warn("ApplicationType has no data — Phases 5+ may fail. Seed ApplicationType manually via the Blazor UI.");
        if (eduLevel == null)
            Log.Warn("EducationLevel has no data — education records will be skipped.");

        bool lookupsFailed =
            country == null || position == null || department == null ||
            duration == null || region == null || appType == null;

        if (lookupsFailed)
        {
            Log.Error("One or more CRITICAL lookups are empty — cannot import data.yaml.");
            Log.Error("country="    + (country    == null ? "NULL" : "OK"));
            Log.Error("position="   + (position   == null ? "NULL" : "OK"));
            Log.Error("department=" + (department == null ? "NULL" : "OK"));
            Log.Error("duration="   + (duration   == null ? "NULL" : "OK"));
            Log.Error("region="     + (region     == null ? "NULL" : "OK"));
            Log.Error("appType="    + (appType    == null ? "NULL" : "OK"));
            Log.Error("");
            Log.Error("Lookup rows are synced by Visa2026.Blazor.Server (LookupCatalogSyncUpdater), not by this tool.");
            if (department == null)
                Log.Error("Department is empty — tenant/department.json may have no rows, or catalog sync did not run after the file was updated.");
            Log.Error("If ApplicationType exists but Country/Region/etc. do not, Module updaters did not run on this database.");
            Log.Error("Fix: restart the Blazor app once with updaters forced, then run the importer again:");
            Log.Error("  - Visual Studio: stop app, set user env FORCE_XAF_DB_UPDATE=true, F5, wait for startup, unset flag.");
            Log.Error("  - Or: .\\scripts\\local\\Set-ForceXafDbUpdate.ps1 -Enable -EnvFile .env.dev  (Docker dev stack)");
            Log.Error("In app console/logs, confirm lines like: LookupCatalogSyncUpdater: country ... created=");
            Log.Error("See docs/LOOKUP_SEEDING.md and docs/ENVIRONMENTS.md (FORCE_XAF_DB_UPDATE).");
            return;
        }
        Log.Ok("Phase 2 complete — all required lookup data fetched.");
        #endregion

        // ===================================================================
        #region Phase 3 — Organization singleton and project contract
        // ===================================================================
        Log.Phase("Phase 3: Loading organization profile and project contract");

        Log.Step("Loading company profile (singleton)...");
        var companyProfile = (await api.QueryAsync<CompanyProfileDto>("CompanyProfile", "$top=1")).FirstOrDefault();
        if (companyProfile == null)
        {
            Log.Error("No CompanyProfile found. Start the Blazor app once so OrganizationSingletonSeedUpdater can seed singletons.");
            return;
        }
        Log.Ok($"CompanyProfile loaded: {companyProfile.Name} ({companyProfile.Id})");

        // Load the default project contract
        Log.Step("Loading project contract from database...");
        var contracts = await api.QueryAsync<ProjectContract>("ProjectContract", "$filter=IsDefault eq true&$top=1");
        var projectContract = contracts.FirstOrDefault();
        if (projectContract == null)
        {
            var allContracts = await api.GetAllAsync<ProjectContract>("ProjectContract");
            projectContract = allContracts.FirstOrDefault();
        }
        if (projectContract == null) { Log.Error("No ProjectContract found. Start the app once (tenant lookup catalogs) or import data.yaml Shared scenario."); return; }
        Log.Ok($"ProjectContract loaded: {projectContract.NameTm} ({projectContract.Id})");

        _ = organizationImporter;

        Log.Ok("Phase 3 complete.");
        #endregion

        // ===================================================================
        #region Phase 4 — Onboard Employee
        // ===================================================================
        Log.Phase("Phase 4: Onboarding Employee");
        Person? person = null;
        var excelImporter = new ExcelImporter(api, runOptions);

        string? dataYaml = null;
        string? dataXlsx = null;

        if (yamlImportMode)
        {
            dataYaml = ResolveInputFile(yamlFileSpec);
            if (dataYaml == null)
            {
                Log.Error($"YAML file not found: '{yamlFileSpec}'.");
                Log.Error("Place seed/scenarios.index.yaml in the output directory, pass a path, or set DATA_YAML_PATH.");
                return;
            }
            if (!HasArg(args, "--skip-visibility-preflight"))
            {
                Log.Step("Preflight: validating seed visibility vs server ApplicationType...");
                var seedVisibility = ApplicationTypeVisibilityCatalog.Load();
                await ApplicationTypeVisibilityPreflight.EnsureSeedVisibilityMatchesServerAsync(api, seedVisibility);
                Log.Ok("Seed visibility matches server.");
            }
            Log.Info($"Importing scenarios from '{Path.GetFullPath(dataYaml)}'...");
            await excelImporter.ImportByScenariosFromYamlAsync(dataYaml);
        }
        else
        {
            dataYaml = YamlSeedCatalog.ResolveExistingSeedPath(null, AppContext.BaseDirectory)
                         ?? ResolveInputFile(YamlSeedCatalog.LegacyMonolithicFileName);
            dataXlsx = ResolveInputFile("data.xlsx");

            if (dataYaml != null)
            {
                if (!HasArg(args, "--skip-visibility-preflight"))
                {
                    Log.Step("Preflight: validating seed visibility vs server ApplicationType...");
                    var seedVisibility = ApplicationTypeVisibilityCatalog.Load();
                    await ApplicationTypeVisibilityPreflight.EnsureSeedVisibilityMatchesServerAsync(api, seedVisibility);
                    Log.Ok("Seed visibility matches server.");
                }
                Log.Info($"Found seed data at '{dataYaml}' — importing scenarios from YAML...");
                await excelImporter.ImportByScenariosFromYamlAsync(dataYaml);
                if (dataXlsx != null)
                {
                    var importedPersons = await api.GetAllAsync<Person>("Person");
                    person = importedPersons.LastOrDefault();
                    if (person != null) Log.Info($"Selected Person from YAML: {person.FullName} ({person.Id})");
                }
            }
            else if (dataXlsx != null)
            {
                Log.Info("Found data.xlsx — importing by scenarios (falls back to full import if no Scenarios sheet)...");
                await excelImporter.ImportByScenariosAsync(dataXlsx);
                var importedPersons = await api.GetAllAsync<Person>("Person");
                person = importedPersons.LastOrDefault();
                if (person != null) Log.Info($"Selected Person from Excel: {person.FullName} ({person.Id})");
            }
            else if (File.Exists("employees.xlsx"))
            {
                Log.Info("Found employees.xlsx — importing Persons sheet only...");
                await excelImporter.ImportSheetAsync("employees.xlsx", "Persons");
                var importedPersons = await api.GetAllAsync<Person>("Person");
                person = importedPersons.LastOrDefault();
                Log.Info($"Person after Excel import: {(person == null ? "NULL — will use demo fallback" : person.FullName)}");
            }
            else if (File.Exists("employees.csv"))
            {
                Log.Info("Found employees.csv — bulk importing persons...");
                var csvPersons = CsvParser.Parse("employees.csv", row =>
                {
                    string Val(int index) => (index < row.Count) ? row[index].Trim() : "";
                    return new Person
                    {
                        FirstName = Val(0), LastName = Val(1), Email = Val(2),
                        DateOfBirth = DateTime.TryParse(Val(3), out var dob) ? dob : DateTime.MinValue,
                        BirthPlace = Val(4), ForeignAddress = Val(5), IsEmployee = true,
                        ProjectContract = projectContract
                    };
                }, hasHeader: true).ToList();

                Log.Info($"Parsed {csvPersons.Count} rows from CSV.");
                if (csvPersons.Any())
                {
                    await personImporter.BulkImportAsync(csvPersons);
                    var lastEmail = csvPersons.Last().Email;
                    person = (await api.QueryAsync<Person>("Person", $"$filter=Email eq '{lastEmail}'")).FirstOrDefault();
                    Log.Info($"Re-queried person by email '{lastEmail}': {(person == null ? "NOT FOUND" : person.FullName)}");
                }
            }
            else
            {
                Log.Warn("No import file found (seed/scenarios.index.yaml / data.xlsx / employees.xlsx / employees.csv).");
            }
        }

        Log.Ok("Phase 4 complete.");
        #endregion

        // ===================================================================
        // Phases 4 (programmatic), 5, and 7 only run when data.xlsx is NOT
        // present. When data.xlsx is used, all records are seeded by the
        // scenario-based Excel import above.
        // ===================================================================
        if (dataYaml == null && dataXlsx == null)
        {
        // ===================================================================
        #region Phase 4 (programmatic) — Demo / CSV / employees.xlsx fallback
        // ===================================================================
        if (person == null)
        {
            Log.Info("Creating demo person as fallback...");
            person = await personImporter.CreateOneAsync(new Person
            {
                FirstName = "John", LastName = "Smith", DateOfBirth = new DateTime(1985, 1, 1),
                BirthPlace = "London", Gender = gender, Nationality = country, CountryOfBirth = country,
                MaritalStatus = maritalStatus, ForeignAddress = "456 Oak Avenue", ForeignAddressCountry = country,
                ProjectContract = projectContract, IsEmployee = true,
                Email = $"j.smith.{Guid.NewGuid().ToString()[..4]}@example.com"
            });
        }
        if (person == null) { Log.Error("Person creation/import failed — aborting."); return; }
        Log.Ok($"Targeting Person for Application: {person.FullName}");

        Log.Step("Creating passport...");
        var passport = await passportImporter.CreateOneAsync("P123456", "S98765", "UKPA", DateTime.Today.AddYears(-5), DateTime.Today.AddYears(5), person.Id, passportType!.Id, country.Id);
        if (passport == null) { Log.Error("Passport creation failed — aborting."); return; }
        Log.Ok($"Passport: {passport.Id}");

        Log.Step("Creating education...");
        var education = await educationImporter.CreateOneAsync(person.Id, eduLevel!.Id, eduInstitution!.Id, country.Id, specialty!.Id, "2007");
        if (education == null) { Log.Error("Education creation failed — aborting."); return; }
        Log.Ok($"Education: {education.Id}");

        Log.Step("Creating position history...");
        var history = await historyImporter.CreateOneAsync(person.Id, position.Id, department.Id, DateTime.Today.AddMonths(-1));
        if (history == null) { Log.Error("PositionHistory creation failed — aborting."); return; }
        Log.Ok($"PositionHistory: {history.Id}");

        Log.Step("Creating medical record...");
        var medicalRecord = await medicalRecordImporter.CreateOneAsync(person.Id, "MED998877", DateTime.Today, duration.Id);
        if (medicalRecord == null) { Log.Error("MedicalRecord creation failed — aborting."); return; }
        Log.Ok($"MedicalRecord: {medicalRecord.Id}");

        Log.Ok("Phase 4 (programmatic) complete.");
        #endregion

        // ===================================================================
        #region Phase 5 — ApplicationProfileInstance
        // ===================================================================
        Log.Phase("Phase 5: Creating Application");

        Log.Step("Creating application...");
        var application = await applicationImporter.CreateOneAsync(DateTime.Today, ApplicationTypeCategory.Employee, appType.Id);
        if (application == null) { Log.Error("ApplicationProfileInstance creation failed — aborting."); return; }
        Log.Ok($"Application: {application.Id}");

        Log.Step("Creating application item...");
        var appItem = await appItemImporter.CreateOneAsync(
            application.Id,
            person.Id,
            passport.Id,
            currentPositionHistoryId: history.Id);
        if (appItem == null) { Log.Error("ApplicationItem creation failed — aborting."); return; }
        Log.Ok($"ApplicationItem: {appItem.Id}");

        Log.Step("Logging initial application progress...");
        await appProgressImporter.CreateOneAsync(application.Id, appState!.Id, DateTime.Now, "ApplicationProfileInstance submitted.");
        Log.Ok("Phase 5 complete.");
        #endregion

        // ===================================================================
        #region Phase 7 — Miscellaneous Records
        // ===================================================================
        Log.Phase("Phase 7: Creating Miscellaneous Records");

        Log.Step("Creating lodging...");
        var lodging = await lodgingImporter.CreateOneAsync("Company Guesthouse", "100 Main Street");
        if (lodging != null)
        {
            Log.Ok($"Lodging: {lodging.Id}");
            Log.Step("Creating address of residence...");
            var cities = await api.QueryAsync<City>("City", "$filter=Name eq 'Ashgabat'&$expand=Region&$top=1");
            var city = cities.FirstOrDefault();
            if (city == null)
            {
                Log.Warn("City 'Ashgabat' not found in lookup catalogs — address skipped.");
            }
            else
            {
                await addressImporter.CreateOneAsync(
                    person.Id,
                    ResidenceType.Lodging,
                    lodging.FullAddress,
                    city.Region?.Id,
                    city.Id,
                    DateTime.Today.AddYears(1),
                    lodging.Id);
            }
            Log.Ok("AddressOfResidence created.");
        }
        else Log.Warn("Lodging creation failed — address skipped.");

        Log.Step("Creating travel history...");
        // Note: TravelHistory is abstract. We must create a specific concrete type.
        var arrivalPayload = new Dictionary<string, object?> {
            ["Person"] = new { ID = person.Id },
            ["TravelDate"] = DateTime.Today.AddDays(-10),
            ["CheckPoint"] = new { ID = (await api.QueryAsync<CheckPoint>("CheckPoint", "$top=1")).First().Id },
            ["@odata.type"] = "#Visa2026.Module.BusinessObjects.ExternalArrival"
        };
        await api.CreateAsync<object>("TravelHistory", arrivalPayload);
        Log.Ok("TravelHistory created.");

        // BusinessTrip creation removed — fields moved to ApplicationProfileInstance (BusinessTripStartDate, BusinessTripEndDate, BusinessTripPurpose).

        Log.Ok("Phase 7 complete.");
        #endregion

        } // end: dataYaml == null && dataXlsx == null

        sw.Stop();
        Log.Phase($"Import complete. Total time: {sw.Elapsed:mm\\:ss\\.fff}");
    }
    catch (Exception ex)
    {
        sw.Stop();
        Log.Error($"UNHANDLED EXCEPTION after {sw.Elapsed:mm\\:ss\\.fff}");
        Log.Error($"Type:    {ex.GetType().Name}");
        Log.Error($"Message: {ex.Message}");
        if (ex.InnerException != null)
            Log.Error($"Inner:   {ex.InnerException.Message}");
        Log.Error($"Stack trace:");
        foreach (var line in (ex.StackTrace ?? "").Split('\n'))
            Log.Error($"  {line.Trim()}");
    }
}
finally
{
    Log.Close();
    if (!Console.IsInputRedirected)
    {
        Console.WriteLine("\nPress any key to exit.");
        Console.ReadKey();
    }
}

// -----------------------------------------------------------------------
// Logging helper
// -----------------------------------------------------------------------
static class Log
{
    private static StreamWriter? _file;
    private static readonly object _lock = new();

    public static void Init()
    {
        // OnPrem-Sync redirects stdout to the wave log; without flush, progress lines
        // stay buffered for minutes during ApplicationItem / large upserts.
        if (Console.Out is StreamWriter consoleOut)
            consoleOut.AutoFlush = true;
        var path = Path.Combine(
            AppContext.BaseDirectory,
            $"import_{DateTime.Now:yyyyMMdd_HHmmss}.log");
        _file = new StreamWriter(path, append: false, System.Text.Encoding.UTF8) { AutoFlush = true };
        Info($"Log file: {path}");
    }

    public static void Info (string msg) => Write("INF", msg, ConsoleColor.Gray);
    public static void Ok   (string msg) => Write(" OK", msg, ConsoleColor.Green);
    public static void Warn (string msg) => Write("WRN", msg, ConsoleColor.Yellow);
    public static void Error(string msg) => Write("ERR", msg, ConsoleColor.Red);
    public static void Phase(string msg) => Write("===", msg, ConsoleColor.Cyan);
    public static void Step (string msg) => Write("---", msg, ConsoleColor.White);

    private static void Write(string level, string msg, ConsoleColor color)
    {
        var line = $"{DateTime.Now:HH:mm:ss.fff} [{level}] {msg}";
        lock (_lock)
        {
            var prev = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(line);
            Console.ForegroundColor = prev;
            _file?.WriteLine(line);
        }
    }

    public static void Close() => _file?.Close();
}