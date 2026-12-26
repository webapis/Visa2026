using DevExpress.ExpressApp.ApplicationBuilder;
using DevExpress.ExpressApp.Blazor.ApplicationBuilder;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.ExpressApp.Security;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Sentry;
using Visa2026.Blazor.Server.Services;
using Microsoft.AspNetCore.OData;
using Visa2026.Blazor.Server.WebApi;   // <-- our new extension namespace
using Visa2026.Module.Module_Interface;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ExcelReports;
using Visa2026.Module.Services.UserReports;
using Visa2026.Module.Services.StateNotifications;
using Visa2026.Module.Services.Feedback;
using Visa2026.Module.Services.WordReports;
using Visa2026.Module.Services.ApplicationItemLinkedDocuments;
using Visa2026.Module.Services.ApplicationWorkspace;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ApplicationPersonLink;
using Visa2026.Module.Services.ApplicationProfileWizard;
using Visa2026.Module.Services.ApplicationProfilePicker;
using Visa2026.Module.Services.ApplicationProfileOverview;
using Visa2026.Module.Services.ApplicationProfileCatalog;
using Visa2026.Module.Services.OfficerShell;
using Visa2026.Module.Services.PersonDossier;
using Visa2026.Module.Services.PersonLinkedDocuments;
using Visa2026.Module.Services.HeaderLinkedDocuments;
using Visa2026.Blazor.Server.Localization;
using Visa2026.Blazor.Server.Hubs;
using Visa2026.Blazor.Server.Middleware;
using Visa2026.Module.Services.RuntimeLogging;
using Visa2026.Module.DatabaseUpdate;
using Visa2026.Module.Services.ImportHistory;
using Visa2026.Module.Services.ReportDashboard;
using Visa2026.Module.Services.TemplateConvert;
using Visa2026.Module.Services.TemplateScan;
using Visa2026.Blazor.Server.Services.ImportHistory;
using Visa2026.Blazor.Server.Mail;

namespace Visa2026.Blazor.Server
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            long maxUploadBytes = Configuration.GetValue<long?>("FileUpload:MaxRequestBodyBytes") ?? 10485760L;
            if (maxUploadBytes < 6 * 1024 * 1024)
                maxUploadBytes = 10485760L;
            int multipartLimit = maxUploadBytes > int.MaxValue ? int.MaxValue : (int)maxUploadBytes;
            services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = multipartLimit;
                options.ValueLengthLimit = multipartLimit;
            });

            services.AddSingleton(typeof(Microsoft.AspNetCore.SignalR.HubConnectionHandler<>), typeof(ProxyHubConnectionHandler<>));

            var appHolder = new XafApplicationHolder();
            services.AddSingleton(appHolder);

            services.AddRazorPages();
            services.AddServerSideBlazor();
            services.AddHttpClient();
            services.AddHttpContextAccessor();
            services.AddVisaApplicationRuntimeLogging(Configuration);
            services.AddVisaSentry(Configuration);
            services.AddScoped<CircuitHandler, CircuitHandlerProxy>();
            VisaLocalization.ConfigureServices(services);
            services.AddXaf(Configuration, builder =>
            {
                builder.UseApplication<Visa2026BlazorApplication>();
                builder.Modules
                    .AddAuditTrailEFCore()
                    .AddCloning()
                    .AddConditionalAppearance()
                    .AddFileAttachments()
                    .AddNotifications()
                    .AddOffice()
                    .AddReports(options =>
                    {
                        options.EnableInplaceReports = true;
                        options.ReportDataType = typeof(DevExpress.Persistent.BaseImpl.EF.ReportDataV2);
                        options.ReportStoreMode = DevExpress.ExpressApp.ReportsV2.ReportStoreModes.XML;
                    })
                    .AddValidation(options =>
                    {
                        options.AllowValidationDetailsAccess = false;
                    })
                    .AddViewVariants()
                    .Add<Visa2026.Module.Visa2026Module>()
                    .Add<Visa2026BlazorModule>();
                builder.AddBuildStep(application =>
                {
                    appHolder.Application = application;
                    // One-shot (e.g. Docker): FORCE_XAF_DB_UPDATE=true runs all ModuleUpdaters every start — slow; remove after DB is updated.
                    // Compose may set the var to "" when unset; GetValue<bool> throws on empty — only treat true/1 as enabled.
                    var forceXaf = Configuration["FORCE_XAF_DB_UPDATE"];
                    if (string.Equals(forceXaf, "true", StringComparison.OrdinalIgnoreCase) || forceXaf == "1")
                    {
                        application.DatabaseUpdateMode = DevExpress.ExpressApp.DatabaseUpdateMode.UpdateDatabaseAlways;
                        Console.WriteLine(
                            "Visa2026: FORCE_XAF_DB_UPDATE is enabled — DatabaseUpdateMode=UpdateDatabaseAlways. " +
                            "Unset after ModuleUpdaters have run once.");
                    }
                    else
                    {
                        // UpdateDatabaseAlways runs ModuleUpdater + schema work on every launch (very slow).
                        // UpdateOldDatabase runs only when DB version is behind the app (schema / ModuleInfo check).
#if DEBUG
                        if (System.Diagnostics.Debugger.IsAttached
                            && application.CheckCompatibilityType == DevExpress.ExpressApp.CheckCompatibilityType.DatabaseSchema)
                            application.DatabaseUpdateMode = DevExpress.ExpressApp.DatabaseUpdateMode.UpdateDatabaseAlways;
                        else
                            application.DatabaseUpdateMode = DevExpress.ExpressApp.DatabaseUpdateMode.UpdateOldDatabase;
#else
                        application.DatabaseUpdateMode = DevExpress.ExpressApp.DatabaseUpdateMode.UpdateOldDatabase;
#endif
                    }

                    // Hosted PDF/Word batch workers start with the host; run schema update here so their tables exist.
                    try
                    {
                        application.CheckCompatibility();
                    }
                    catch (Exception ex)
                    {
                        ApplicationRuntimeLogStartupCapture.CaptureError(
                            ApplicationRuntimeLogErrorCodes.InfraDbUpdate,
                            $"{typeof(Startup).FullName}",
                            "XAF CheckCompatibility failed during application build.",
                            ex);
                        throw;
                    }

                    // Hot reload can swap Module DLLs without re-running CheckCompatibility; heal PG schema idempotently.
                    // Skip until People exists — CREATE TABLE heals on an empty DB make EF EnsureCreated no-op.
                    var connectionString = Configuration.GetConnectionString("DefaultConnection")
                        ?? Configuration.GetConnectionString("ConnectionString");
                    if (!string.IsNullOrWhiteSpace(connectionString)
                        && PostgresRelationExists.All(connectionString, "People"))
                    {
                        ApplicationProfileInstanceCutoverSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstanceProgressProcessNumberSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstanceProgressResultNumberSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstanceProgressExceptionalDateSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstanceRecycleBinSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstanceProgressSubmissionDocumentSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstanceProgressFilesSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationTypeCapabilityFlagsSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileSchemaSql.ApplyIfMissing(connectionString);
                        BusinessTripLookupSchemaSql.ApplyIfMissing(connectionString);
                        InvitationAddressSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationWorkspaceSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileAddress2RecentSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileSavedAddressSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileSavedLocationSchemaSql.ApplyIfMissing(connectionString);
                        WorkPermitLocationGrantSchemaSql.ApplyIfMissing(connectionString);
                        EmployeePositionHistoryDocumentSchemaSql.ApplyIfMissing(connectionString);
                        BorderZoneSourceVisaSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstanceExclusionSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstancePeopleSkipNavSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstanceChildSkipNavSchemaSql.ApplyIfMissing(connectionString);
                        VisaIssuingApplicationProfileInstanceSchemaSql.ApplyIfMissing(connectionString);
                        VisaListQueryIndexesSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationItemsDropSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationMigrationSlaProfileDropSchemaSql.ApplyIfMissing(connectionString);
                        ProjectContractApprovalLegProfileSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationWorkspacePostgresViewsSql.ApplyIfMissing(connectionString);
                        PersonIncompleteDataSchemaSql.ApplyIfMissing(connectionString);
                        PersonPendingItemSchemaSql.ApplyIfMissing(connectionString);
                        CompanyProfileRegistrationDateSchemaSql.ApplyIfMissing(connectionString);
                        AuthorizedSignatoryPassportExpirationDateSchemaSql.ApplyIfMissing(connectionString);
                        PassportCancellationSchemaSql.ApplyIfMissing(connectionString);
                        PersonPreviousWorkplacesInTurkmenistanSchemaSql.ApplyIfMissing(connectionString);
                        PersonSavedDetailsSchemaSql.ApplyIfMissing(connectionString);
                        PersonPhotoPrintSchemaSql.ApplyIfMissing(connectionString);
                        PersonEmploymentCertificateSchemaSql.ApplyIfMissing(connectionString);
                        PdfGenerationBatchPhotoCopiesSchemaSql.ApplyIfMissing(connectionString);
                        PositionPurposeSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationUserCaseWorkspaceLayoutSchemaSql.ApplyIfMissing(connectionString);
                        InvitationLegacyShapeSchemaSql.ApplyIfMissing(connectionString);
                        ApplicationProfileInstanceListQueryIndexesSchemaSql.ApplyIfMissing(connectionString);
                        ReportDashboardExcelTemplateSchemaSql.ApplyIfMissing(connectionString);
                        WorkPermitQuotaSettingsSchemaSql.ApplyIfMissing(connectionString);
                        VisaIssueWindowSettingsSchemaSql.ApplyIfMissing(connectionString);
                ReportDashboardExcelBundleSettingsSchemaSql.ApplyIfMissing(connectionString);
                EmployeeSearchColumnSettingsSchemaSql.ApplyIfMissing(connectionString);
                EmployeeSearchFavoriteSettingsSchemaSql.ApplyIfMissing(connectionString);
                        ReportDashboardRosterSnapshotSchemaSql.ApplyIfMissing(connectionString);
                        ReportDashboardPostgresViewsHealSql.ApplyIfMissing(connectionString);
                    }
                });
                builder.ObjectSpaceProviders
                    .AddSecuredEFCore()
                    .WithAuditedDbContext(contexts =>
                    {
                        contexts.Configure<Visa2026.Module.BusinessObjects.Visa2026EFCoreDbContext, Visa2026.Module.BusinessObjects.Visa2026AuditingDbContext>(
                            (serviceProvider, businessObjectDbContextOptions) =>
                            {
                                string connectionString = Configuration.GetConnectionString("DefaultConnection")
                                    ?? Configuration.GetConnectionString("ConnectionString");
                                ArgumentNullException.ThrowIfNull(connectionString);
                                DatabaseProviderDetector.ConfigureEfCore(businessObjectDbContextOptions, connectionString);
                                // Required for HasChangeTrackingStrategy(ChangingAndChangedNotifications*) with BaseImpl types (e.g. FileData):
                                // proxies supply INotifyPropertyChanged / INotifyPropertyChanging on the CLR types. See DX doc XAF0031 / 404292.
                                businessObjectDbContextOptions.UseChangeTrackingProxies();
                                businessObjectDbContextOptions.UseObjectSpaceLinkProxies();
                                businessObjectDbContextOptions.UseLazyLoadingProxies();
                            },
                            (serviceProvider, auditHistoryDbContextOptions) =>
                            {
                                string connectionString = Configuration.GetConnectionString("DefaultConnection")
                                    ?? Configuration.GetConnectionString("ConnectionString");
                                ArgumentNullException.ThrowIfNull(connectionString);
                                DatabaseProviderDetector.ConfigureEfCore(auditHistoryDbContextOptions, connectionString);
                                auditHistoryDbContextOptions.UseChangeTrackingProxies();
                                auditHistoryDbContextOptions.UseObjectSpaceLinkProxies();
                                auditHistoryDbContextOptions.UseLazyLoadingProxies();
                            });
                    })
                    .AddNonPersistent();
                builder.Security
                    .UseIntegratedMode(options =>
                    {
                        options.Lockout.Enabled = true;
                        options.RoleType = typeof(PermissionPolicyRole);
                        options.UserType = typeof(Visa2026.Module.BusinessObjects.ApplicationUser);
                        options.UserLoginInfoType = typeof(Visa2026.Module.BusinessObjects.ApplicationUserLoginInfo);
                        options.Events.OnSecurityStrategyCreated += securityStrategy =>
                        {
                            ((SecurityStrategy)securityStrategy).PermissionsReloadMode = PermissionsReloadMode.NoCache;
                        };
                    })
                    .AddPasswordAuthentication(options =>
                    {
                        options.IsSupportChangePassword = true;
                    });
            });
            services.AddScoped<XafCultureInfoService>();
            services.AddScoped<IXafCultureInfoService, VisaXafCultureInfoService>();

            // ── Web API (auth, OData, Swagger) ────────────────────────────
            services.AddVisaWebApi(Configuration);
            // ──────────────────────────────────────────────────────────────

            services.Configure<TempFileCleanupSettings>(Configuration.GetSection("TempFileCleanupSettings"));
            services.AddScoped<IPdfFormFillerService, PdfFormFillerService>();
            services.AddScoped<IWordReportBundleBuilder, WordReportBundleBuilder>();
            services.AddScoped<ApplicationWordReportEntryGenerator>();
            services.AddSingleton<ApplicationWordReportOfficePreviewPdfConverter>();
            services.AddScoped<IFileDownloader, BlazorFileDownloader>();
            services.AddScoped<IReportVisibilityCacheService, ReportVisibilityCacheService>();
            if (Visa2026.Module.MailMergeFeature.Enabled)
                services.AddScoped<IMailMergeVisibilityCacheService, MailMergeVisibilityCacheService>();

            // User-defined Word report templates
            services.AddScoped<IUserReportPlaceholderExtractor, UserReportPlaceholderExtractor>();
            services.AddScoped<IUserReportValidationService, UserReportValidationService>();
            services.AddScoped<IUserReportVisibilityService, UserReportVisibilityService>();
            services.AddScoped<IUserReportGenerator, UserReportGenerator>();
            services.AddScoped<IExcelTemplatePlaceholderExtractor, ExcelTemplatePlaceholderExtractor>();
            services.AddScoped<IExcelReportValidationService, ExcelReportValidationService>();
            services.AddScoped<IExcelReportGenerator, ExcelReportGenerator>();
            services.AddSingleton<IUserReportPlaceholderCatalogService, UserReportPlaceholderCatalogService>();
        services.AddUserReportTemplateStaging(Configuration);
            services.AddTemplateConvert(Configuration);
            services.AddTemplateScan(Configuration);
            services.AddHostedService<TempFileCleanupService>();
            services.AddHostedService<PdfGenerationBatchWorkerService>();
            services.AddHostedService<WordReportGenerationBatchWorkerService>();
            services.AddHostedService<PersonExportBatchWorkerService>();
            services.AddSingleton<Visa2026.Module.Services.VisaExtFilterService>();
            services.AddSingleton<Visa2026.Module.Services.VisaTransferFilterService>();
            services.AddSingleton<Visa2026.Module.Services.VisaFilterService>();
            services.AddSingleton<Visa2026.Module.Services.VisaStateFilterService>();
            services.AddSingleton<Visa2026.Module.Services.VisaCancelExtFilterService>();
            services.AddSingleton<Visa2026.Module.Services.VisaCancellationFilterService>();
            services.AddSingleton<Visa2026.Module.Services.RegistrationStateFilterService>();
            services.AddSingleton<Visa2026.Module.Services.StateNotifications.BoStateNotificationInboxFilterService>();
            services.AddSingleton<IBoStateNotificationSummaryService, BoStateNotificationPrototypeSummaryService>();
            services.AddScoped<IUserFeedbackSubmitService, UserFeedbackSubmitService>();
            services.AddSingleton<BoStateNotificationNavigationHelper>();
            services.AddSingleton<PersonDossierNavigationHelper>();
            services.AddScoped<IPersonDossierPendingOpen, PersonDossierPendingOpen>();
            services.AddScoped<IApplicationWorkspacePendingOpen, ApplicationWorkspacePendingOpen>();
            services.AddScoped<IApplicationProfileWizardPendingOpen, ApplicationProfileWizardPendingOpen>();
            services.AddScoped<IApplicationProfileWizardSession, ApplicationProfileWizardSession>();
            services.AddScoped<IApplicationProfilePickerContext, ApplicationProfilePickerContextHolder>();
            services.AddScoped<IApplicationProfilePickerQueryService, ApplicationProfilePickerQueryService>();
            services.AddScoped<IApplicationProfileOverviewPendingOpen, ApplicationProfileOverviewPendingOpen>();
            services.AddScoped<IApplicationProfileOverviewQueryService, ApplicationProfileOverviewQueryService>();
            services.AddScoped<IApplicationProfileCatalogQueryService, ApplicationProfileCatalogQueryService>();
            services.AddScoped<IApplicationProfileCatalogReload, ApplicationProfileCatalogReload>();
            // Singleton: Case Workspace and instance ListViews must share one event bus.
            // Scoped left ProgressChanged subscribers on a different instance than NotifyProgressChanged.
            services.AddSingleton<IApplicationProfileInstanceDeletedNotifier, ApplicationProfileInstanceDeletedNotifier>();
            services.AddScoped<ApplicationProfileInstanceRecycleBinSession>();
            services.AddScoped<IOfficerShellPendingOpen, OfficerShellPendingOpen>();
            services.AddScoped<IOfficerShellStagedQueryService, OfficerShellStagedQueryService>();
            services.AddScoped<IOfficerShellInProcessQueryService, OfficerShellInProcessQueryService>();
            services.AddScoped<IOfficerShellNavQueryService, OfficerShellNavQueryService>();
            services.AddScoped<IOfficerShellStartProcessService, OfficerShellStartProcessService>();
            services.AddScoped<IOfficerShellCaseProgressService, OfficerShellCaseProgressService>();
            services.AddScoped<IApplicationProfileInstanceExclusionService, ApplicationProfileInstanceExclusionService>();
            services.AddScoped<IApplicationProfileInstanceStatePreviewService, ApplicationProfileInstanceStatePreviewService>();
            services.AddScoped<IApplicationProfileInstancePersonLinkQueryService, ApplicationProfileInstancePersonLinkQueryService>();
            services.AddScoped<IssuedComposeRibbonBridge>();
            services.AddScoped<WorkPermitEditBridge>();
            services.AddScoped<InvitationEditBridge>();
            services.AddScoped<RejectionEditBridge>();
            services.AddScoped<ApplicationWorkspacePersonUiActions>();
            services.AddScoped<IApplicationWorkspacePersonUiActions>(sp =>
                sp.GetRequiredService<ApplicationWorkspacePersonUiActions>());
            services.AddScoped<ApplicationWorkspaceMockQueryService>();
            services.AddScoped<ApplicationWorkspaceQueryService>();
            services.AddScoped<IApplicationWorkspaceQueryService, ApplicationWorkspaceQueryService>();
            services.Configure<ImportHistoryOptions>(Configuration.GetSection(ImportHistoryOptions.SectionName));
            services.AddSingleton<IImportReimportHistoryReader, ImportReimportHistoryReader>();
            services.AddScoped<ReportDashboardQueryService>();
            services.AddScoped<ReportDashboardMockQueryService>();
            services.AddScoped<IReportDashboardQueryService, ReportDashboardHybridQueryService>();
            services.AddScoped<ReportDashboardNavigationRequest>();
            services.AddScoped<ApplicationItemDocumentCopyPdfMerger>();
            services.AddScoped<PersonDocumentCopyPdfMerger>();
            services.AddScoped<PersonDossierPdfBuilder>();
            services.AddScoped<PersonExportPacker>();
            services.AddScoped<PersonExportBatchEnqueueService>();
            services.AddSingleton<IPersonExportBatchTrackNotifier, PersonExportBatchTrackNotifier>();
            services.AddScoped<HeaderDocumentCopyPdfMerger>();
            services.AddScoped<ApplicationItemDocumentBatchSummaryPdfBuilder>();
            services.AddScoped<ApplicationItemDocumentFileAccess>();
            services.AddScoped<PersonDocumentFileAccess>();
            services.AddScoped<HeaderDocumentFileAccess>();
            services.AddScoped<ApplicationProfileInstanceProgressMinistryLetterFileAccess>();
            services.AddScoped<IFilePreviewSource, ApplicationProfileInstanceProgressLetterPreviewSource>();
            services.AddScoped<IFilePreviewSource, UserReportTemplateFilePreviewSource>();
            services.AddScoped<IFilePreviewSource, ApplicationProfileTemplateFilePreviewSource>();
            services.AddScoped<IFilePreviewSource, ApplicationProfileInstanceExclusionLetterPreviewSource>();
            services.AddScoped<IFilePreviewSource, ApplicationProfileInstanceExclusionRosterPreviewSource>();
            services.AddScoped<IFilePreviewSource, ApplicationProfileInstanceExclusionTemplatePreviewSource>();
            services.AddScoped<IReportDashboardExcelPreviewStore, ReportDashboardExcelPreviewStore>();
            services.AddScoped<IFilePreviewSource, ReportDashboardExcelFilePreviewSource>();
            services.AddScoped<IFilePreviewSource, FileDataPreviewSource>();
            services.AddScoped<FilePreviewSourceRegistry>();
            services.AddScoped<Visa2026.Module.Services.PreviewSlot.IVisaPreviewSlotService, VisaPreviewSlotService>();
            services.AddScoped<Visa2026.Module.Services.PreviewSlot.IApprovalLegCatalogChangeNotifier, Visa2026.Module.Services.PreviewSlot.ApprovalLegCatalogChangeNotifier>();
            services.AddScoped<ApplicationProfileInstancePersonPdfBatchEnqueueService>();
            services.AddScoped<ApplicationItemDocumentPackageEnqueueService>();
            services.AddScoped<ApplicationWordReportPackageCatalogService>();
            services.AddScoped<ResminamalarCaseCatalogCache>();
            services.AddScoped<ApplicationWordReportBatchEnqueueService>();
            services.AddSingleton<IWordReportBatchTrackNotifier, WordReportBatchTrackNotifier>();
            services.AddScoped<ApplicationWordReportPackageFileAccess>();
            services.AddScoped<UserReportTemplateStagingUiService>();
            services.AddSingleton<TemplateEditRibbonTokenService>();
            services.AddScoped<TemplateEditDesktopBroker>();
            services.AddSingleton<ReportOfficePreviewBroker>();
            services.AddScoped<UserReportTemplateEditLinkService>();
            services.AddScoped<ApplicationWordReportPackageEnqueueService>();
            services.AddVisaOfficerMail(Configuration);
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            ApplicationRuntimeLogStartupCapture.Attach(
                app.ApplicationServices.GetRequiredService<ApplicationRuntimeLogQueue>());

            var connectionString = Configuration.GetConnectionString("DefaultConnection")
                ?? Configuration.GetConnectionString("ConnectionString");
            // Configure() runs before CheckCompatibility. Creating satellite tables on an empty DB
            // makes EF EnsureCreated no-op, so People/users never appear and login cannot succeed.
            if (!string.IsNullOrWhiteSpace(connectionString)
                && PostgresRelationExists.All(connectionString, "People"))
            {
                // Additive ProcessNumber / capability / Person incomplete columns and Report Dashboard vw_rd_* views when ModuleUpdater skips.
                ApplicationProfileInstanceCutoverSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstanceProgressProcessNumberSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstanceProgressResultNumberSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstanceProgressExceptionalDateSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstanceRecycleBinSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstanceProgressSubmissionDocumentSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstanceProgressFilesSchemaSql.ApplyIfMissing(connectionString);
                ApplicationTypeCapabilityFlagsSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileSchemaSql.ApplyIfMissing(connectionString);
                BusinessTripLookupSchemaSql.ApplyIfMissing(connectionString);
                InvitationAddressSchemaSql.ApplyIfMissing(connectionString);
                ApplicationWorkspaceSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileAddress2RecentSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileSavedAddressSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileSavedLocationSchemaSql.ApplyIfMissing(connectionString);
                        WorkPermitLocationGrantSchemaSql.ApplyIfMissing(connectionString);
                        EmployeePositionHistoryDocumentSchemaSql.ApplyIfMissing(connectionString);
                        BorderZoneSourceVisaSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstanceExclusionSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstancePeopleSkipNavSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstanceChildSkipNavSchemaSql.ApplyIfMissing(connectionString);
                VisaIssuingApplicationProfileInstanceSchemaSql.ApplyIfMissing(connectionString);
                VisaListQueryIndexesSchemaSql.ApplyIfMissing(connectionString);
                ApplicationItemsDropSchemaSql.ApplyIfMissing(connectionString);
                ApplicationMigrationSlaProfileDropSchemaSql.ApplyIfMissing(connectionString);
                ProjectContractApprovalLegProfileSchemaSql.ApplyIfMissing(connectionString);
                ApplicationWorkspacePostgresViewsSql.ApplyIfMissing(connectionString);
                PersonIncompleteDataSchemaSql.ApplyIfMissing(connectionString);
                PersonPendingItemSchemaSql.ApplyIfMissing(connectionString);
                CompanyProfileRegistrationDateSchemaSql.ApplyIfMissing(connectionString);
                AuthorizedSignatoryPassportExpirationDateSchemaSql.ApplyIfMissing(connectionString);
                PassportCancellationSchemaSql.ApplyIfMissing(connectionString);
                PersonPreviousWorkplacesInTurkmenistanSchemaSql.ApplyIfMissing(connectionString);
                PersonSavedDetailsSchemaSql.ApplyIfMissing(connectionString);
                PersonPhotoPrintSchemaSql.ApplyIfMissing(connectionString);
                PersonEmploymentCertificateSchemaSql.ApplyIfMissing(connectionString);
                PdfGenerationBatchPhotoCopiesSchemaSql.ApplyIfMissing(connectionString);
                PositionPurposeSchemaSql.ApplyIfMissing(connectionString);
                ApplicationUserCaseWorkspaceLayoutSchemaSql.ApplyIfMissing(connectionString);
                InvitationLegacyShapeSchemaSql.ApplyIfMissing(connectionString);
                PersonExportBatchSchemaSql.ApplyIfMissing(connectionString);
                EmailDocumentCopiesSchemaSql.ApplyIfMissing(connectionString);
                ApplicationProfileInstanceListQueryIndexesSchemaSql.ApplyIfMissing(connectionString);
                ReportDashboardExcelTemplateSchemaSql.ApplyIfMissing(connectionString);
                WorkPermitQuotaSettingsSchemaSql.ApplyIfMissing(connectionString);
                VisaIssueWindowSettingsSchemaSql.ApplyIfMissing(connectionString);
                ReportDashboardExcelBundleSettingsSchemaSql.ApplyIfMissing(connectionString);
                EmployeeSearchColumnSettingsSchemaSql.ApplyIfMissing(connectionString);
                EmployeeSearchFavoriteSettingsSchemaSql.ApplyIfMissing(connectionString);
                ReportDashboardRosterSnapshotSchemaSql.ApplyIfMissing(connectionString);
                ReportDashboardPostgresViewsHealSql.ApplyIfMissing(connectionString);
            }

            ApplicationUserThemePreferenceStartupGate.EnsureReady(
                app.ApplicationServices,
                app.ApplicationServices.GetService<ILoggerFactory>()?.CreateLogger(typeof(ApplicationUserThemePreferenceStartupGate)));

            bool easyTestHost = EasyTestHostMode.IsEnabled;
            var httpsPort = Configuration.GetValue<int?>("Https:Port") ?? 0;

            if (env.IsDevelopment() || easyTestHost)
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                if (httpsPort > 0)
                    app.UseHsts();
            }

            // EasyTest listens on http://localhost:5050 only; HTTPS redirect/HSTS breaks Blazor script loading on CI.
            if (!easyTestHost && httpsPort > 0)
                app.UseHttpsRedirection();

            // Officer-shell HTML prototype: directory URL must resolve to index.html before Blazor fallback.
            app.Use(async (context, next) =>
            {
                var path = context.Request.Path.Value ?? string.Empty;
                if (path.Equals("/officer-shell", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.Redirect("/officer-shell/");
                    return;
                }
                if (path.Equals("/officer-shell/", StringComparison.OrdinalIgnoreCase))
                    context.Request.Path = "/officer-shell/index.html";
                await next();
            });

            VisaLocalization.UseVisaRequestLocalization(app);
            var staticContentTypes = new FileExtensionContentTypeProvider();
            staticContentTypes.Mappings[".mjs"] = "text/javascript";
            app.UseStaticFiles(new StaticFileOptions
            {
                ContentTypeProvider = staticContentTypes
            });
            app.UseODataBatching();
            app.UseRouting();
            app.UseSentryTracing();
            app.UseMiddleware<CorrelationIdMiddleware>();
            app.UseMiddleware<MigrationImportContextMiddleware>();

            // ── Web API middleware (Swagger UI + /api/challenge fix) ───────
            app.UseVisaWebApi(env);
            // ──────────────────────────────────────────────────────────────

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseAntiforgery();
            app.UseXaf();

            // After UseXaf so ValueManager is AsyncValueManager (profile template OnSaving uses SecuritySystem).
            ApplicationProfileSeedGate.EnsureSynced(
                app.ApplicationServices,
                app.ApplicationServices.GetService<ILoggerFactory>()?.CreateLogger(typeof(ApplicationProfileSeedGate)));

            // After UseXaf so ValueManager is AsyncValueManager (template OnSaving uses SecuritySystem).
            UserReportTemplateSeedGate.EnsureSeeded(
                app.ApplicationServices,
                app.ApplicationServices.GetService<ILoggerFactory>()?.CreateLogger(typeof(UserReportTemplateSeedGate)));

            // Redirect root "/" to the login page
            app.Use(async (context, next) =>
            {
                if (context.Request.Path == "/")
                {
                    context.Response.Redirect("/LoginPage");
                    return;
                }
                await next();
            });

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapXafEndpoints();
                endpoints.MapBlazorHub();
                endpoints.MapHub<ApplicationRuntimeLogHub>(ApplicationRuntimeLogHubPaths.Route);
                endpoints.MapVisaOfficerMail();
                endpoints.MapControllers();
                endpoints.MapFallbackToPage("/_Host");
            });
        }
    }
}
