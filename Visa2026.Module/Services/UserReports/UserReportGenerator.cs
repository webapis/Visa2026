using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DocumentFormat.OpenXml.Packaging;
using DocxTemplater;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationPersonRoster;

namespace Visa2026.Module.Services.UserReports
{
    /// <inheritdoc cref="IUserReportGenerator"/>
    public class UserReportGenerator : IUserReportGenerator
    {
        private readonly IUserReportPlaceholderExtractor _placeholderExtractor;

        public UserReportGenerator(IUserReportPlaceholderExtractor placeholderExtractor)
        {
            _placeholderExtractor = placeholderExtractor;
        }

        public async Task GenerateAsync(
            UserReportTemplate template,
            ApplicationProfileInstance application,
            Stream outputStream,
            IList<ApplicationRosterMergeLine>? applicationItems = null)
        {
            var data = BuildDataDictionary(template, application, applicationItems);
            PopulateSyntheticRowsIfNeeded(template, application, data, applicationItems);

            await EnsureDataCoversDocumentPlaceholdersAsync(template, application, data, applicationItems)
                .ConfigureAwait(false);
            EnsureForma16RowsWhenNeeded(template, data, application, applicationItems);
            EnsureSahsyKagyzRowsWhenNeeded(template, data, application, applicationItems);
            EnsureWizaYatyrylmakSanawRowsWhenNeeded(template, data, application, applicationItems);
            EnsureSanawyRowsWhenNeeded(template, data, application, applicationItems);
            var unnumberCancelBlocks = EnsureCancelVisaWorkPermitListRows(template, data, application, applicationItems);
            await EnsureRowsCoverDocumentTokensAsync(
                    template,
                    data,
                    applicationItems is { Count: > 0 }
                        ? applicationItems
                        : UserReportMergeDataHelper.GetActiveApplicationItems(application))
                .ConfigureAwait(false);
            await RenderTemplateAsync(
                template,
                data,
                outputStream,
                applicationItems,
                unnumberCancelBlocks,
                CancelVisaWorkPermitListGeneration.RewritesPeriod(application));
        }

        public async Task GenerateAsync(UserReportTemplate template, ApplicationRosterMergeLine applicationItem, Stream outputStream)
        {
            if (applicationItem.ApplicationProfileInstance != null
                && UserReportMergeDataHelper.UsesSingleDocumentItemList(template))
            {
                await GenerateAsync(template, applicationItem.ApplicationProfileInstance, outputStream, [applicationItem])
                    .ConfigureAwait(false);
                return;
            }

            var applicationItems = new List<ApplicationRosterMergeLine> { applicationItem };
            var data = BuildDataDictionary(template, applicationItem);
            if (template.RootBoType == UserReportBoType.ApplicationItem)
                data["rows"] = UserReportMergeDataHelper.BuildSingleItemRowsForTemplate(applicationItem, template);

            if (applicationItem.ApplicationProfileInstance != null)
            {
                EnsureForma16RowsWhenNeeded(template, data, applicationItem.ApplicationProfileInstance, applicationItems);
                EnsureSahsyKagyzRowsWhenNeeded(template, data, applicationItem.ApplicationProfileInstance, applicationItems);
                EnsureWizaYatyrylmakSanawRowsWhenNeeded(template, data, applicationItem.ApplicationProfileInstance, applicationItems);
                EnsureSanawyRowsWhenNeeded(template, data, applicationItem.ApplicationProfileInstance, applicationItems);
            }

            await EnsureDataCoversDocumentPlaceholdersAsync(template, applicationItem, data, applicationItems)
                .ConfigureAwait(false);
            var unnumberCancelBlocks = EnsureCancelVisaWorkPermitListRows(
                template, data, applicationItem.ApplicationProfileInstance, applicationItems);
            await EnsureRowsCoverDocumentTokensAsync(template, data, applicationItems).ConfigureAwait(false);
            await RenderTemplateAsync(
                template,
                data,
                outputStream,
                applicationItems,
                unnumberCancelBlocks,
                CancelVisaWorkPermitListGeneration.RewritesPeriod(applicationItem.ApplicationProfileInstance));
        }

        /// <summary>
        /// A list of the <c>cancel_visa_wp</c>, <c>cancel_invitation_wp</c>, or <c>cancel_invitation</c> profile always gets the cancel rows,
        /// whatever its file name and whether or not Extract stored its placeholders.
        /// </summary>
        private static bool EnsureCancelVisaWorkPermitListRows(
            UserReportTemplate template,
            Dictionary<string, object> data,
            ApplicationProfileInstance? application,
            IList<ApplicationRosterMergeLine>? applicationItems)
        {
            if (application == null
                || !CancelVisaWorkPermitListGeneration.Applies(application)
                || !CancelVisaWorkPermitListGeneration.IsWordList(template.TemplateFile?.Content))
                return false;

            data["rows"] = UserReportMergeDataHelper.BuildWizaYatyrylmakSanawStyleRows(application, applicationItems);
            return true;
        }

        private Dictionary<string, object> BuildDataDictionary(
            UserReportTemplate template,
            object rootObject,
            IList<ApplicationRosterMergeLine>? applicationItems = null)
        {
            var headerApplication = rootObject as ApplicationProfileInstance
                ?? (rootObject as ApplicationRosterMergeLine)?.ApplicationProfileInstance;
            var data = headerApplication != null
                ? UserReportMergeDataHelper.BuildApplicationHeaderDictionary(headerApplication)
                : new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            // Map each validated placeholder to its value
            foreach (var placeholder in template.Placeholders.Where(p => p.IsValid && !p.IsRowProperty))
            {
                var bindKey = NormalizeBindModelKey(placeholder.PlaceholderKey.TrimStart('#'));
                if (bindKey.StartsWith("rows.", StringComparison.OrdinalIgnoreCase))
                    continue;

                var value = UserReportMergeDataHelper.GetPropertyValueFromItemOrApplication(
                    rootObject,
                    placeholder.ResolvedPropertyPath);
                if (UserReportMergeDataHelper.IsMissingMergeValue(value)
                    && data.TryGetValue(bindKey, out var existing)
                    && !UserReportMergeDataHelper.IsMissingMergeValue(existing))
                    continue;

                data[bindKey] = UserReportPlaceholderBindingHelper.CoerceMergeValue(
                    value,
                    placeholder.ResolvedPropertyPath);
            }

            // Handle collection placeholders
            foreach (var collectionPlaceholder in template.Placeholders.Where(p => p.IsCollection && p.IsValid))
            {
                var collectionName = NormalizeBindModelKey(collectionPlaceholder.PlaceholderKey.TrimStart('#'));
                if (string.Equals(collectionName, "rows", StringComparison.OrdinalIgnoreCase)
                    && (template.RootBoType == UserReportBoType.ApplicationItem
                        || template.RootBoType == UserReportBoType.ApplicationProfileInstance))
                {
                    continue;
                }

                var collectionData = GetCollectionData(
                    rootObject,
                    collectionPlaceholder.ResolvedPropertyPath,
                    template,
                    applicationItems);
                data[collectionName] = collectionData;
            }

            EnrichMergeDictionary(data);
            return data;
        }

        private static void EnrichMergeDictionary(Dictionary<string, object> data) =>
            UserReportPlaceholderAliasRegistry.EnrichDictionary(data);

        /// <summary>
        /// Fills <c>{{#ds.rows}}</c> from <see cref="Application.ApplicationItems"/> when the template does not map to a real collection property.
        /// </summary>
        private static void PopulateSyntheticRowsIfNeeded(
            UserReportTemplate template,
            ApplicationProfileInstance application,
            Dictionary<string, object> data,
            IList<ApplicationRosterMergeLine>? applicationItems = null)
        {
            if (!TemplateUsesSyntheticRowsCollection(template))
                return;

            data["rows"] = ResolveSyntheticRows(application, template, applicationItems);
        }

        private static object ResolveSyntheticRows(
            ApplicationProfileInstance application,
            UserReportTemplate template,
            IList<ApplicationRosterMergeLine>? applicationItems)
        {
            if (UserReportMergeDataHelper.TemplateUsesPersonListRowPlaceholders(template.Placeholders)
                || UserReportMergeDataHelper.IsSanawUserReportTemplate(template))
                return UserReportMergeDataHelper.BuildSanawyStyleRows(application, applicationItems);
            if (UserReportMergeDataHelper.TemplateUsesRegistrationForm16RowPlaceholders(template, template.Placeholders))
                return UserReportMergeDataHelper.BuildRegistrationForm16StyleRows(application, applicationItems);
            if (UserReportMergeDataHelper.TemplateUsesSahsyKagyzRowPlaceholders(template, template.Placeholders))
                return UserReportMergeDataHelper.BuildSahsyKagyzStyleRows(application, applicationItems);
            if (UserReportMergeDataHelper.TemplateUsesWizaYatyrylmakSanawRowPlaceholders(template, template.Placeholders))
                return UserReportMergeDataHelper.BuildWizaYatyrylmakSanawStyleRows(application, applicationItems);
            return BuildLaborContractStyleRows(application, applicationItems);
        }

        /// <summary>Replaces labor-contract (or mis-detected) row dictionaries with <see cref="UserReportMergeDataHelper.BuildRegistrationForm16StyleRows"/>.</summary>
        private static void EnsureForma16RowsWhenNeeded(
            UserReportTemplate template,
            Dictionary<string, object> data,
            ApplicationProfileInstance application,
            IList<ApplicationRosterMergeLine>? applicationItems)
        {
            if (!UserReportMergeDataHelper.TemplateUsesRegistrationForm16RowPlaceholders(template, template.Placeholders)
                && !UserReportMergeDataHelper.IsForma16UserReportTemplate(template))
            {
                return;
            }

            data["rows"] = UserReportMergeDataHelper.BuildRegistrationForm16StyleRows(application, applicationItems);
        }

        /// <summary>Replaces labor-contract row dictionaries with <see cref="UserReportMergeDataHelper.BuildSahsyKagyzStyleRows"/>.</summary>
        private static void EnsureSahsyKagyzRowsWhenNeeded(
            UserReportTemplate template,
            Dictionary<string, object> data,
            ApplicationProfileInstance application,
            IList<ApplicationRosterMergeLine>? applicationItems)
        {
            if (!UserReportMergeDataHelper.TemplateUsesSahsyKagyzRowPlaceholders(template, template.Placeholders)
                && !UserReportMergeDataHelper.IsSahsyKagyzUserReportTemplate(template))
            {
                return;
            }

            data["rows"] = UserReportMergeDataHelper.BuildSahsyKagyzStyleRows(application, applicationItems);
        }

        private static void EnsureWizaYatyrylmakSanawRowsWhenNeeded(
            UserReportTemplate template,
            Dictionary<string, object> data,
            ApplicationProfileInstance application,
            IList<ApplicationRosterMergeLine>? applicationItems)
        {
            if (!UserReportMergeDataHelper.TemplateUsesWizaYatyrylmakSanawRowPlaceholders(template, template.Placeholders)
                && !UserReportMergeDataHelper.IsWizaYatyrylmakSanawUserReportTemplate(template))
            {
                return;
            }

            data["rows"] = UserReportMergeDataHelper.BuildWizaYatyrylmakSanawStyleRows(application, applicationItems);
        }

        private static void EnsureSanawyRowsWhenNeeded(
            UserReportTemplate template,
            Dictionary<string, object> data,
            ApplicationProfileInstance application,
            IList<ApplicationRosterMergeLine>? applicationItems)
        {
            if (!UserReportMergeDataHelper.ShouldUseSanawyStyleRows(template, template.Placeholders))
                return;

            data["rows"] = UserReportMergeDataHelper.BuildSanawyStyleRows(application, applicationItems);
        }

        private static bool TemplateUsesSyntheticRowsCollection(UserReportTemplate template)
        {
            if (template.Placeholders == null || !template.Placeholders.Any())
                return false;

            return template.Placeholders.Any(p =>
                p.IsValid
                && (p.IsCollection
                    && string.Equals(
                        NormalizeBindModelKey(p.PlaceholderKey.TrimStart('#')),
                        "rows",
                        StringComparison.OrdinalIgnoreCase)
                    || p.PlaceholderKey.Contains("rows.", StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>
        /// Row dictionary keys aligned with the built-in labor contract item Word report and Contract.docx.
        /// </summary>
        private static List<Dictionary<string, object>> BuildLaborContractStyleRows(
            ApplicationProfileInstance application,
            IList<ApplicationRosterMergeLine>? applicationItems = null)
        {
            var items = applicationItems != null && applicationItems.Count > 0
                ? applicationItems.Where(i => i != null)
                : ApplicationRosterHelper.GetMergeLineItems(application)
                    .Where(i => i != null);

            return items.Select(BuildLaborContractRowDictionary).ToList();
        }

        private static Dictionary<string, object> BuildLaborContractRowDictionary(ApplicationRosterMergeLine item)
        {
            return new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                ["Person_FullName"] = item.Person_FullName ?? string.Empty,
                ["Person_DateOfBirthText"] = item.Person_DateOfBirthText ?? string.Empty,
                ["Position_PositionTm"] = item.Position_PositionTm ?? string.Empty,
                ["Passport_Number"] = item.Passport_Number ?? string.Empty,
                ["Application_SponsorName"] = item.Application_SponsorName ?? string.Empty,
                ["Application_SponsorSignatory"] = item.Application_SponsorSignatory ?? string.Empty,
                ["Application_CompanyAddress"] = item.Application_CompanyAddress ?? string.Empty,
                ["Application_CompanyRegistryAddressLine"] = item.Application_CompanyRegistryAddressLine ?? string.Empty,
                ["CompanyHead_FullName"] = item.CompanyHead_FullName ?? string.Empty,
                ["CompanyHead_PassportLine"] = item.CompanyHead_PassportLine ?? string.Empty,
                ["CompanyHead_PassportExpirationDateText"] = item.CompanyHead_PassportExpirationDateText ?? string.Empty,
                ["Representative_FullName"] = item.Representative_FullName ?? string.Empty,
                ["Representative_PassportLine"] = item.Representative_PassportLine ?? string.Empty,
                ["Representative_Phone"] = item.Representative_Phone ?? string.Empty,
                ["Representative_PassportPhoneLine"] = item.Representative_PassportPhoneLine ?? string.Empty,
                ["CompanyHead_PassportNumber"] = item.CompanyHead_PassportNumber ?? string.Empty,
                ["Application_Company_PhoneNumber"] = item.Application_Company_PhoneNumber ?? string.Empty,
                ["Application_Company_TaxInformation"] = item.Application_Company_TaxInformation ?? string.Empty,
                ["Application_Company_RegistrationDateText"] = item.Application_Company_RegistrationDateText ?? string.Empty,
                ["Contract_StartDateText"] = item.Contract_StartDateText ?? string.Empty,
                ["Contract_ExpirationDateText"] = item.Contract_ExpirationDateText ?? string.Empty,
                ["Contract_PeriodFallbackText"] = item.Contract_PeriodFallbackText ?? string.Empty,
                ["Contract_SalaryText"] = item.Contract_SalaryText ?? string.Empty,
                ["Salary_CurrencyCode"] = item.Salary_CurrencyCode ?? string.Empty,
            };
        }

        /// <summary>
        /// DocxTemplater <c>BindModel("ds", data)</c> expects dictionary keys to be property names <em>under</em> <c>ds</c>
        /// (e.g. <c>FullApplicationNumber</c>), while authors often type <c>{{ds.FullApplicationNumber}}</c> in Word,
        /// which extracts as <c>ds.FullApplicationNumber</c>. Strip a leading <c>ds.</c> so merge matches the template.
        /// </summary>
        private static string NormalizeBindModelKey(string placeholderKeyWithoutLoopPrefix)
        {
            if (string.IsNullOrWhiteSpace(placeholderKeyWithoutLoopPrefix))
                return placeholderKeyWithoutLoopPrefix ?? string.Empty;

            var k = placeholderKeyWithoutLoopPrefix.Trim();
            if (k.StartsWith("ds.", StringComparison.OrdinalIgnoreCase) && k.Length > 3)
                return k.Substring(3);

            return k;
        }

        /// <summary>
        /// DocxTemplater requires every <c>{{ds.*}}</c> token in the file to exist on the bound model. Placeholder rows
        /// may be missing or invalid after edits; merge tokens from a live scan of the template so generation still works.
        /// </summary>
        private async Task EnsureDataCoversDocumentPlaceholdersAsync(
            UserReportTemplate template,
            object rootObject,
            Dictionary<string, object> data,
            IList<ApplicationRosterMergeLine>? applicationItems = null)
        {
            var content = template.TemplateFile.Content;
            if (content == null || content.Length == 0)
                return;

            using var scanStream = new MemoryStream(content, 0, content.Length, writable: false, publiclyVisible: true);
            var tokens = await _placeholderExtractor.ExtractPlaceholdersAsync(scanStream).ConfigureAwait(false);
            var tokenList = tokens.Distinct(StringComparer.Ordinal).ToList();

            if (UserReportMergeDataHelper.ShouldUseSanawyStyleRows(template, template.Placeholders, tokenList))
            {
                if (rootObject is ApplicationProfileInstance applicationRoot)
                    data["rows"] = UserReportMergeDataHelper.BuildSanawyStyleRows(applicationRoot, applicationItems);
                else if (rootObject is ApplicationRosterMergeLine item && item.ApplicationProfileInstance != null)
                    data["rows"] = UserReportMergeDataHelper.BuildSanawyStyleRows(
                        item.ApplicationProfileInstance,
                        applicationItems ?? [item]);
            }

            UserReportMergeDataHelper.PromoteLooseRowTokensOntoRoot(
                tokenList,
                data,
                rootObject,
                applicationItems);

            foreach (var raw in tokenList)
            {
                if (string.IsNullOrWhiteSpace(raw))
                    continue;

                // {{/ds.Collection}} close markers — not bind keys
                if (raw.StartsWith("/", StringComparison.Ordinal))
                    continue;

                // Dot row tokens ({{.Person_NationalityCode}}) bind on rows collection items, not on ds root
                if (raw.StartsWith(".", StringComparison.Ordinal))
                {
                    if (UserReportMergeDataHelper.TemplateUsesRegistrationForm16RowPlaceholders(template, template.Placeholders)
                        || UserReportMergeDataHelper.IsForma16UserReportTemplate(template))
                    {
                        if (rootObject is ApplicationProfileInstance application)
                            data["rows"] = UserReportMergeDataHelper.BuildRegistrationForm16StyleRows(application, applicationItems);
                    }
                    else if (UserReportMergeDataHelper.TemplateUsesSahsyKagyzRowPlaceholders(template, template.Placeholders)
                             || UserReportMergeDataHelper.IsSahsyKagyzUserReportTemplate(template))
                    {
                        if (rootObject is ApplicationProfileInstance application)
                            data["rows"] = UserReportMergeDataHelper.BuildSahsyKagyzStyleRows(application, applicationItems);
                    }

                    continue;
                }

                var withoutHash = raw.TrimStart('#');
                var bindKey = NormalizeBindModelKey(withoutHash);
                if (string.IsNullOrEmpty(bindKey))
                    continue;

                if (raw.StartsWith("#", StringComparison.Ordinal))
                {
                    if (!data.ContainsKey(bindKey))
                        data[bindKey] = GetCollectionData(rootObject, bindKey, template, applicationItems);
                    continue;
                }

                if (bindKey.StartsWith("rows.", StringComparison.OrdinalIgnoreCase)
                    && data.ContainsKey("rows"))
                {
                    continue;
                }

                if (bindKey.StartsWith("ApplicationItems.", StringComparison.OrdinalIgnoreCase)
                    && data.ContainsKey("ApplicationItems"))
                {
                    continue;
                }

                if (UserReportPlaceholderBindingHelper.IsImageInjectorToken(raw.Trim()))
                    continue;

                var scanned = UserReportMergeDataHelper.GetPropertyValueFromItemOrApplication(rootObject, bindKey);
                if (!data.ContainsKey(bindKey)
                    || (UserReportMergeDataHelper.IsMissingMergeValue(data[bindKey])
                        && !UserReportMergeDataHelper.IsMissingMergeValue(scanned)))
                {
                    data[bindKey] = UserReportPlaceholderBindingHelper.CoerceMergeValue(scanned, bindKey);
                }
            }
        }

        /// <summary>
        /// Each row builder knows one document family (contract, sanaw, Forma 16, şahsy kagyz). A list with other
        /// columns printed blanks for every code its builder left out, so read those codes from the person line.
        /// </summary>
        private async Task EnsureRowsCoverDocumentTokensAsync(
            UserReportTemplate template,
            Dictionary<string, object> data,
            IList<ApplicationRosterMergeLine> applicationItems)
        {
            var content = template.TemplateFile.Content;
            if (content == null || content.Length == 0)
                return;
            if (!data.TryGetValue("rows", out var rowsObj)
                || rowsObj is not IEnumerable<Dictionary<string, object>> rowDicts)
                return;

            using var scanStream = new MemoryStream(content, 0, content.Length, writable: false, publiclyVisible: true);
            var tokens = await _placeholderExtractor.ExtractPlaceholdersAsync(scanStream).ConfigureAwait(false);
            UserReportMergeDataHelper.FillMissingRowTokens(rowDicts.ToList(), applicationItems, tokens);
        }

        private object GetCollectionData(
            object rootObject,
            string collectionPath,
            UserReportTemplate template,
            IList<ApplicationRosterMergeLine>? applicationItems = null)
        {
            if (string.Equals(collectionPath, "rows", StringComparison.OrdinalIgnoreCase))
            {
                if (rootObject is ApplicationProfileInstance application)
                    return ResolveSyntheticRows(application, template, applicationItems);
                if (rootObject is ApplicationRosterMergeLine item && item.ApplicationProfileInstance != null)
                    return ResolveSyntheticRows(item.ApplicationProfileInstance, template, applicationItems);
            }

            // Photo roster templates: typed rows with byte[] for WordUserReportImageInjector ({{IMAGE:Person_Photo}}).
            if (string.Equals(collectionPath, "ApplicationItems", StringComparison.OrdinalIgnoreCase))
            {
                var items = new List<object>();
                IEnumerable<ApplicationRosterMergeLine> source = applicationItems != null
                    ? applicationItems.Where(i => i != null)
                    : (GetPropertyValue(rootObject, collectionPath) as IEnumerable)?
                        .OfType<ApplicationRosterMergeLine>()
                    ?? Enumerable.Empty<ApplicationRosterMergeLine>();

                foreach (var ai in source)
                    items.Add(ApplicationItemPhotoMergeRow.From(ai));

                return items;
            }

            var collection = GetPropertyValue(rootObject, collectionPath) as IEnumerable;
            if (collection == null)
                return new List<Dictionary<string, object>>();

            var rows = new List<Dictionary<string, object>>();
            int rowNum = 1;
            foreach (var item in collection)
            {
                var rowDict = new Dictionary<string, object>();
                rowDict["RowNumber"] = rowNum++;

                foreach (var rowPlaceholder in template.Placeholders.Where(p => p.IsRowProperty && p.IsValid))
                {
                    var placeholderKey = rowPlaceholder.PlaceholderKey.TrimStart('.');
                    var bindKey = UserReportPlaceholderBindingHelper.StripFormatterSuffix(placeholderKey);
                    var canonicalPath = UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(
                        string.IsNullOrWhiteSpace(rowPlaceholder.ResolvedPropertyPath) ? bindKey : rowPlaceholder.ResolvedPropertyPath);
                    var value = GetPropertyValue(item, canonicalPath);
                    rowDict[bindKey] = UserReportPlaceholderBindingHelper.CoerceMergeValue(value, canonicalPath);
                }

                EnrichMergeDictionary(rowDict);
                rows.Add(rowDict);
            }

            return rows;
        }

        private object? GetPropertyValue(object obj, string propertyPath)
        {
            if (obj == null || string.IsNullOrEmpty(propertyPath))
                return null;

            return UserReportMergeDataHelper.GetPropertyValue(obj, propertyPath);
        }

        private Task RenderTemplateAsync(
            UserReportTemplate template,
            Dictionary<string, object> data,
            Stream outputStream,
            IList<ApplicationRosterMergeLine>? applicationItems = null,
            bool unnumberCancelBlocks = false,
            bool rewriteCancelPeriod = false)
        {
            var content = template.TemplateFile.Content;
            if (content == null || content.Length == 0)
                throw new InvalidOperationException("User report template file has no content.");

            content = EducationJoinedPlaceholder.RewriteDocx(content);
            content = PassportChangeListGeneration.RewriteDocx(content);
            if (unnumberCancelBlocks && rewriteCancelPeriod)
                content = CancelVisaWorkPermitListGeneration.RewriteDocx(content);
            if (unnumberCancelBlocks)
                UnnumberCancelRows(data);

            if (data.TryGetValue("rows", out var rowsObj)
                && rowsObj is IEnumerable<Dictionary<string, object>> rowDicts)
            {
                var list = rowDicts.Cast<IDictionary<string, object>>().ToList();
                data["rows"] = list;
                content = PassportChangeListGeneration.ExpandDocx(content, list);
                content = WordScanTableRowExpander.ExpandPrototypeTableRow(content, list);
                content = WordScanTableRowExpander.ExpandPrototypeParagraph(content, list);
            }

            using var templateStream = new MemoryStream(content, 0, content.Length, writable: false, publiclyVisible: true);
            var docxTemplate = DocxTemplateFactory.Open(templateStream);

            docxTemplate.BindModel("ds", data);

            using var merged = new MemoryStream();
            docxTemplate.Save(merged);
            merged.Position = 0;

            var photosByKey = WordUserReportMergeImageExtractor.FromBindData(data);
            if (applicationItems is { Count: > 0 })
                photosByKey = WordUserReportMergeImageExtractor.CoalesceWithApplicationItems(photosByKey, applicationItems);

            byte[] generated;
            if (TemplateUsesImageInjector(template, content))
            {
                using var injected = new MemoryStream();
                WordUserReportImageInjector.Inject(merged, injected, photosByKey);
                generated = injected.ToArray();
            }
            else
            {
                generated = merged.ToArray();
            }

            generated = WordListRepeatingHeader.Apply(generated);
            generated = WordListLastPage.Apply(generated);
            outputStream.Write(generated, 0, generated.Length);

            return Task.CompletedTask;
        }

        private static void UnnumberCancelRows(Dictionary<string, object> data)
        {
            CancelVisaWorkPermitListGeneration.UnnumberRow(data);
            if (!data.TryGetValue("rows", out var rowsObj) || rowsObj is not System.Collections.IEnumerable rows)
                return;

            foreach (var row in rows)
            {
                if (row is IDictionary<string, object> dictionary)
                    CancelVisaWorkPermitListGeneration.UnnumberRow(dictionary);
            }
        }

        private static bool TemplateUsesImageInjector(UserReportTemplate template, byte[] templateContent)
        {
            if (template.Placeholders != null
                && template.Placeholders.Any(p =>
                    UserReportPlaceholderBindingHelper.IsImageInjectorToken(p.PlaceholderKey)))
            {
                return true;
            }

            try
            {
                using var stream = new MemoryStream(templateContent, writable: false);
                using var document = WordprocessingDocument.Open(stream, false);
                var text = document.MainDocumentPart?.Document?.InnerText ?? string.Empty;
                if (WordUserReportImageInjector.PlaceholderRegex.IsMatch(text)
                    || text.Contains("{{IMAGE:", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch (Exception)
            {
                // Fall through to a raw-byte scan of the zip package.
            }

            return System.Text.Encoding.UTF8.GetString(templateContent)
                .Contains("{{IMAGE:", StringComparison.OrdinalIgnoreCase);
        }
    }
}
