using Microsoft.Extensions.Logging;
using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using DevExpress.Data.Filtering;
using DevExpress.Data.Filtering.Helpers;
using DevExpress.ExpressApp;
using System.Drawing.Text;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services
{
    public static class PdfMappingHelper
    {
        private static string NormalizePdfText(string value) => FoldPdfTextSingleLetter(value);

        /// <summary>Same fold the application form prints, used to measure item 18 family lines.</summary>
        internal static string ToPrintedPdfText(string value) => FoldPdfTextSingleLetter(value);

        /// <summary>
        /// One Latin letter per Turkish or Turkmen character, then uppercase.
        /// ç→C, ş→S, ý→Y, ň→N, ž→Z. Digraphs such as SH and CH are not used.
        /// </summary>
        private static string FoldPdfTextSingleLetter(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;

            var s = value
                .Replace("ı", "I").Replace("İ", "I")
                .Replace("ç", "c").Replace("Ç", "C")
                .Replace("ş", "s").Replace("Ş", "S")
                .Replace("ğ", "g").Replace("Ğ", "G")
                .Replace("ü", "u").Replace("Ü", "U")
                .Replace("ö", "o").Replace("Ö", "O")
                .Replace("ä", "a").Replace("Ä", "A")
                .Replace("ž", "z").Replace("Ž", "Z")
                .Replace("ň", "n").Replace("Ň", "N")
                .Replace("ý", "y").Replace("Ý", "Y");

            return s.ToUpperInvariant();
        }

        /// <summary>
        /// Work-permit field 23: uppercase the stored position and keep Turkmen letters.
        /// </summary>
        private static string UppercaseKeepingLetters(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;

            return value
                .Replace("ı", "I").Replace("İ", "I")
                .ToUpperInvariant();
        }

        private static object NormalizePdfValue(object value)
        {
            if (value is not string s)
                return value;

            return NormalizePdfText(s);
        }

        /// <summary>
        /// Resolves a display label to the raw XFA choiceList code using the
        /// provided lookup table. Logs a warning when the value is unrecognised
        /// so the calling code can catch mismatches early.
        /// </summary>
        private static string ResolveRawValue(
            Dictionary<string, string> lookup,
            string displayValue,
            string fieldLabel,
            string fieldKey,
            ILogger logger)
        {
            if (displayValue == null) return null;
            if (lookup.TryGetValue(displayValue, out string raw))
            {
                if (raw != displayValue)
                    logger?.LogDebug(
                        "PDF mapping: [{FieldLabel}] key='{FieldKey}' — resolved display '{Display}' → raw '{Raw}'.",
                        fieldLabel, fieldKey, displayValue, raw);
                return raw;
            }
            logger?.LogWarning(
                "PDF mapping: [{FieldLabel}] key='{FieldKey}' — display value '{Display}' has no known raw mapping. " +
                "Passing value as-is; the field may render blank in the PDF.",
                fieldLabel, fieldKey, displayValue);
            return displayValue; // best-effort pass-through
        }

        private static Image CreateDemoImage()
        {
            var bmp = new Bitmap(150, 200);
            using (var g = Graphics.FromImage(bmp))
            {
                g.FillRectangle(Brushes.LightGray, 0, 0, bmp.Width, bmp.Height);
                g.DrawRectangle(Pens.DarkGray, 0, 0, bmp.Width - 1, bmp.Height - 1);

                var font = new Font("Arial", 16, FontStyle.Bold);
                var stringFormat = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.DrawString("DEMO\nIMAGE", font, Brushes.DimGray, new RectangleF(0, 0, bmp.Width, bmp.Height), stringFormat);
            }
            return bmp;
        }

        public static IList<PdfFormMappingDefinition> GetMappings(IObjectSpace objectSpace)
        {
            var mappings = objectSpace.GetObjectsQuery<PdfFormMapping>()
                .Select(m => new PdfFormMappingDefinition
                {
                    PdfFieldKey = m.PdfFieldKey,
                    Description = m.Description,
                    MappingMode = m.MappingMode,
                    PropertyPath = m.PropertyPath,
                    Expression = m.Expression,
                    ConstantValue = m.ConstantValue
                })
                .ToList();

            return FinalizeMappings(mappings);
        }

        internal static IList<PdfFormMappingDefinition> FinalizeMappings(IList<PdfFormMappingDefinition> mappings)
        {
            var list = mappings?.ToList() ?? [];
            EnsureCoreSeedMappings(list);
            return NormalizeFamilyMemberMappings(list);
        }

        internal static void EnsureCoreSeedMappings(IList<PdfFormMappingDefinition> mappings)
        {
            foreach (var seed in PdfFormMappingSeedCatalog.Core)
            {
                var existing = mappings.FirstOrDefault(m => m.PdfFieldKey == seed.PdfFieldKey);
                if (existing == null)
                {
                    var def = new PdfFormMappingDefinition
                    {
                        PdfFieldKey = seed.PdfFieldKey,
                        Description = seed.Description,
                        MappingMode = seed.Mode,
                    };
                    ApplySeedValue(def, seed);
                    mappings.Add(def);
                    continue;
                }

                existing.Description = seed.Description;
                existing.MappingMode = seed.Mode;
                existing.PropertyPath = null;
                existing.Expression = null;
                existing.ConstantValue = null;
                ApplySeedValue(existing, seed);
            }
        }

        private static void ApplySeedValue(PdfFormMappingDefinition def, PdfFormMappingSeedCatalog.Seed seed)
        {
            switch (seed.Mode)
            {
                case PdfMappingMode.Property:
                    def.PropertyPath = seed.PropertyPath;
                    break;
                case PdfMappingMode.Expression:
                    def.Expression = seed.ExpressionOrConstant;
                    break;
                case PdfMappingMode.Constant:
                    def.ConstantValue = seed.ExpressionOrConstant;
                    break;
            }
        }

        /// <summary>
        /// Item 18 family lines are <c>_181</c>–<c>_183</c>. Legacy DB rows may still map family text to
        /// <c>_241</c> (Wezipe boýunça iş tejribesi). Normalize on every fill so PDF output is correct even
        /// before <see cref="DatabaseUpdate.FamilyMembersPdfFormMappingUpdater"/> persists the fix.
        /// </summary>
        internal static IList<PdfFormMappingDefinition> NormalizeFamilyMemberMappings(IList<PdfFormMappingDefinition> mappings)
        {
            var list = mappings.ToList();

            list.RemoveAll(m =>
                m.PdfFieldKey == PdfFormMappingFamilyFieldKeys.WrongAggregateKey
                && IsFamilyMemberPdfMapping(m));

            EnsureFamilyMaritalLineMapping(list, PdfFormMappingFamilyFieldKeys.Line1Key,
                PdfFormMappingFamilyFieldKeys.MaritalLine1Path, "Family members line 1 (item 18)");
            EnsureFamilyMaritalLineMapping(list, PdfFormMappingFamilyFieldKeys.Line2Key,
                PdfFormMappingFamilyFieldKeys.MaritalLine2Path, "Family members line 2 (item 18)");
            EnsureFamilyMaritalLineMapping(list, PdfFormMappingFamilyFieldKeys.Line3Key,
                PdfFormMappingFamilyFieldKeys.MaritalLine3Path, "Family members line 3 (item 18)");

            EnsurePropertyMapping(list, PdfFormMappingFamilyFieldKeys.EducationPlaceKey,
                PdfFormMappingFamilyFieldKeys.EducationPlacePath, "Education place of study (item 21)");

            return list;
        }

        private static void EnsurePropertyMapping(
            IList<PdfFormMappingDefinition> mappings,
            string pdfFieldKey,
            string propertyPath,
            string description)
        {
            var existing = mappings.FirstOrDefault(m => m.PdfFieldKey == pdfFieldKey);
            if (existing == null)
            {
                mappings.Add(new PdfFormMappingDefinition
                {
                    PdfFieldKey = pdfFieldKey,
                    Description = description,
                    MappingMode = PdfMappingMode.Property,
                    PropertyPath = propertyPath,
                });
                return;
            }

            if (existing.MappingMode == PdfMappingMode.Property
                && string.Equals(existing.PropertyPath, propertyPath, StringComparison.Ordinal))
            {
                return;
            }

            existing.Description = description;
            existing.MappingMode = PdfMappingMode.Property;
            existing.PropertyPath = propertyPath;
            existing.Expression = null;
            existing.ConstantValue = null;
        }

        private static bool IsFamilyMemberPdfMapping(PdfFormMappingDefinition mapping)
        {
            if (mapping.MappingMode != PdfMappingMode.Property || string.IsNullOrEmpty(mapping.PropertyPath))
            {
                return false;
            }

            return mapping.PropertyPath == PdfFormMappingFamilyFieldKeys.AggregatePath
                   || mapping.PropertyPath.StartsWith("Pdf_FamilyMembers", StringComparison.Ordinal)
                   || mapping.PropertyPath.StartsWith("Pdf_Spouse", StringComparison.Ordinal);
        }

        private static void EnsureFamilyMaritalLineMapping(
            IList<PdfFormMappingDefinition> mappings,
            string pdfFieldKey,
            string propertyPath,
            string description)
        {
            var existing = mappings.FirstOrDefault(m => m.PdfFieldKey == pdfFieldKey);
            if (existing == null)
            {
                mappings.Add(new PdfFormMappingDefinition
                {
                    PdfFieldKey = pdfFieldKey,
                    Description = description,
                    MappingMode = PdfMappingMode.Property,
                    PropertyPath = propertyPath,
                });
                return;
            }

            if (existing.MappingMode == PdfMappingMode.Property
                && string.Equals(existing.PropertyPath, propertyPath, StringComparison.Ordinal))
            {
                return;
            }

            existing.Description = description;
            existing.MappingMode = PdfMappingMode.Property;
            existing.PropertyPath = propertyPath;
            existing.Expression = null;
            existing.ConstantValue = null;
        }

        public static void RefreshMappingCache(IObjectSpace objectSpace) { }

        // This method is extracted from ApplicationItemPdfController to be reused.
        public static void MapApplicationData(
            Dictionary<string, object> data,
            ApplicationProfileInstance application,
            ApplicationRosterMergeLine item,
            IObjectSpace objectSpace,
            ILogger logger = null,
            IList<PdfFormMappingDefinition> mappings = null,
            ICollection<string> pdfVisibilityGateNotes = null,
            ApplicationFormVariant formVariant = ApplicationFormVariant.Standard)
        {
            // --- DEBUGGING ---
            // Set to true to bypass database image and use a generated demo image instead.
            const bool useDemoImage = false;
            // -----------------

            void Log(string fieldKey, string fieldLabel, object value)
            {
                if (logger == null) return;
                if (value == null)
                    logger.LogWarning("PDF mapping: [{FieldLabel}] key='{FieldKey}' → NULL (field will be skipped).", fieldLabel, fieldKey);
                else
                    logger.LogDebug("PDF mapping: [{FieldLabel}] key='{FieldKey}' → '{Value}' ({ValueType}).",
                        fieldLabel, fieldKey, value, value.GetType().Name);
            }

            // --- 6. Dynamic Mappings from Database ---
            if (mappings != null)
            {
                foreach (var mapping in mappings)
                {
                    if (string.IsNullOrEmpty(mapping.PdfFieldKey))
                        continue;

                    object val = null;
                    try
                    {
                        switch (mapping.MappingMode)
                        {
                            case PdfMappingMode.Property:
                                if (!string.IsNullOrEmpty(mapping.PropertyPath))
                                {
                                    if (!IsPdfMappingSourceAllowed(application, item, mapping.MappingMode, mapping.PropertyPath, mapping.Expression, logger, pdfVisibilityGateNotes, mapping))
                                        break;
                                    val = GetValueByPath(item, mapping.PropertyPath);
                                }
                                break;
                            case PdfMappingMode.Expression:
                                if (!string.IsNullOrEmpty(mapping.Expression))
                                {
                                    if (!IsPdfMappingSourceAllowed(application, item, mapping.MappingMode, mapping.PropertyPath, mapping.Expression, logger, pdfVisibilityGateNotes, mapping))
                                        break;
                                    var expression = RewriteApplicationRoot(
                                        RewriteLegacyApplicationItemPropertyPath(mapping.Expression));
                                    var evaluator = new ExpressionEvaluator(TypeDescriptor.GetProperties(item), CriteriaOperator.Parse(expression));
                                    val = evaluator.Evaluate(item);
                                }
                                break;
                            case PdfMappingMode.Constant:
                                val = mapping.ConstantValue;
                                break;
                        }

                        if (val != null)
                        {
                            val = formVariant == ApplicationFormVariant.WorkPermit
                                && string.Equals(mapping.PdfFieldKey, WorkPositionKey, StringComparison.Ordinal)
                                && val is string positionText
                                    ? UppercaseKeepingLetters(positionText)
                                    : NormalizePdfValue(val);
                            data[mapping.PdfFieldKey] = val;
                            Log(mapping.PdfFieldKey, $"Dynamic Mapping: {mapping.Description}", val);
                        }
                    }
                    catch (Exception ex)
                    {
                        logger?.LogError(ex, "PDF mapping: Error processing dynamic mapping for key='{Key}' ('{Description}').", mapping.PdfFieldKey, mapping.Description);
                    }
                }
            }

            ApplyPreviousSurname(data, item);
            ApplyInvitationStayFields(data, application, item, objectSpace);
            ApplyRequestedLocationFields(data, application, item, objectSpace);
            ApplyUnderageParentFields(data, item, formVariant);
            RememberVisaDegreeLocalizationKey(data, application);

            logger?.LogDebug("PDF mapping complete. Total keys added to data dictionary: {Count}.", data.Count);
        }

        internal const string PreviousSurnameKey = "topmostSubform[0].Page1[0]._02[0]";
        internal const string UnderageParentsLineKey = "topmostSubform[0].Page1[0]._181[0]";
        internal const string UnderageParentsDetailKey = "topmostSubform[0].Page2[0]._49[0]";
        internal const string WorkPositionKey = "topmostSubform[0].Page1[0]._23[0]";
        internal const string InvitationStayRegionKey = "topmostSubform[0].Page2[0]._33[0]";
        internal const string InvitationStayCityKey = "topmostSubform[0].Page2[0]._34[0]";
        internal const string InvitationStayAddressKey = "topmostSubform[0].Page2[0]._35[0]";
        internal const string RequestedBorderZoneKey = "topmostSubform[0].Page2[0]._31[0]";
        internal const string RequestedWorkPermitLocationKey = "topmostSubform[0].Page2[0]._38[0]";

        /// <summary>
        /// Field 2 is the surname at birth. Print it only for a woman who is married or divorced.
        /// </summary>
        private static void ApplyPreviousSurname(
            Dictionary<string, object> data,
            ApplicationRosterMergeLine? item)
        {
            var person = item?.Person;
            if (!PersonPreviousSurname.IsShown(person) || string.IsNullOrWhiteSpace(person!.PreviousSurname))
            {
                data.Remove(PreviousSurnameKey);
                return;
            }

            data[PreviousSurnameKey] = NormalizePdfValue(person.PreviousSurname);
        }

        /// <summary>
        /// Standard form only. An underage family member prints father and mother on the line under item 18
        /// and on item 49. Item 49 prints that parent line, then a comma and space, then the stay address from item 35.
        /// </summary>
        private static void ApplyUnderageParentFields(
            Dictionary<string, object> data,
            ApplicationRosterMergeLine? item,
            ApplicationFormVariant formVariant)
        {
            if (formVariant != ApplicationFormVariant.Standard)
                return;

            var person = item?.Person;
            if (!PersonUnderageParents.IsShown(person))
                return;

            var parents = PersonUnderageParents.FormatLine(person);
            if (!string.IsNullOrWhiteSpace(parents))
            {
                data[UnderageParentsLineKey] = NormalizePdfValue(parents);
                data.Remove(PdfFormMappingFamilyFieldKeys.Line2Key);
                data.Remove(PdfFormMappingFamilyFieldKeys.Line3Key);
            }

            var address = data.TryGetValue(InvitationStayAddressKey, out var stay) ? stay?.ToString() : null;
            var detail = PersonUnderageParents.FormatDetail(parents, address);
            if (string.IsNullOrWhiteSpace(detail))
            {
                data.Remove(UnderageParentsDetailKey);
                return;
            }

            data[UnderageParentsDetailKey] = NormalizePdfValue(detail);
        }

        /// <summary>
        /// Printed field 31 is Barjak serhet ýakalary. Printed field 37 is Hereket çägi.
        /// XFA _31 is field 31. XFA _38 is field 37. Values come from Linked Records.
        /// </summary>
        private static void ApplyRequestedLocationFields(
            Dictionary<string, object> data,
            ApplicationProfileInstance application,
            ApplicationRosterMergeLine? item,
            IObjectSpace? objectSpace)
        {
            SetRequestedLocationField(
                data,
                RequestedBorderZoneKey,
                ResolveRequestedLocation(
                    item?.RequestedBorderZoneLocation,
                    objectSpace,
                    application,
                    item,
                    ApplicationProfileInstancePersonRequestedLocationKind.BorderZone),
                hideNoneValue: true);
            SetRequestedLocationField(
                data,
                RequestedWorkPermitLocationKey,
                ResolveRequestedLocation(
                    item?.RequestedWorkPermitLocation,
                    objectSpace,
                    application,
                    item,
                    ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit),
                hideNoneValue: false);
        }

        private static string? ResolveRequestedLocation(
            string? hydrated,
            IObjectSpace? objectSpace,
            ApplicationProfileInstance? application,
            ApplicationRosterMergeLine? item,
            ApplicationProfileInstancePersonRequestedLocationKind kind)
        {
            var value = hydrated?.Trim();
            if ((string.IsNullOrWhiteSpace(value) || value == "—")
                && objectSpace != null
                && application != null
                && application.ID != Guid.Empty
                && item?.Person != null
                && item.Person.ID != Guid.Empty)
            {
                value = CasePersonRequestedLocation.GetLocations(
                    objectSpace,
                    application.ID,
                    item.Person.ID,
                    kind);
            }

            if (string.IsNullOrWhiteSpace(value) || value == "—")
                return null;
            return value.Trim();
        }

        private static void SetRequestedLocationField(
            Dictionary<string, object> data,
            string key,
            string? value,
            bool hideNoneValue)
        {
            if (string.IsNullOrWhiteSpace(value)
                || (hideNoneValue && BorderZoneSelectionHelper.IsNoneValue(value)))
            {
                data.Remove(key);
                return;
            }

            data[key] = NormalizePdfValue(value);
        }

        /// <summary>
        /// Fields 33–34: region and city codes inferred from Address 1, then Address 2 when Address 1 has no match.
        /// Field 35: the full Linked Records Address 2 text, then Address 1, including region and city.
        /// Address 2 is optional. Both application forms use this order.
        /// Legacy InvitationAddress remains only when neither Address 1 nor Address 2 has text.
        /// </summary>
        private static void ApplyInvitationStayFields(
            Dictionary<string, object> data,
            ApplicationProfileInstance application,
            ApplicationRosterMergeLine? item,
            IObjectSpace? objectSpace)
        {
            var profile = application?.ApplicationProfile;
            if (profile == null)
                return;

            var address1 = FirstStayText(item?.Address1Text, application.Address1DefaultText);
            var address2 = FirstStayText(item?.Address2Text, application.Address2DefaultText);
            var stayAddress = PdfStayAddressFromFreeText.Combine(address2, address1);

            if (profile.RequireAddress1 || stayAddress.Length > 0)
            {
                SetInvitationStayField(data, InvitationStayAddressKey, stayAddress);

                if (address1.Length > 0 || address2.Length > 0)
                {
                    var catalog = PdfStayAddressFromFreeText.ResolveCatalog(objectSpace);
                    var codes = ExtractStayCodes(address1, address2, stayAddress, catalog);
                    SetInvitationStayCode(data, InvitationStayRegionKey, codes.RegionCode);
                    SetInvitationStayCode(data, InvitationStayCityKey, codes.CityCode);
                }

                return;
            }

#pragma warning disable CS0618
            if (profile.RequireInvitationAddress != true)
                return;
#pragma warning restore CS0618

            var stay = application.InvitationAddress;
            SetInvitationStayField(data, InvitationStayRegionKey, stay?.Region?.PdfForm_Code);
            SetInvitationStayField(data, InvitationStayCityKey, stay?.City?.PdfForm_Code);
            SetInvitationStayField(data, InvitationStayAddressKey, InvitationAddressText.StayAddress(stay));
        }

        private static void RememberVisaDegreeLocalizationKey(Dictionary<string, object> data, ApplicationProfileInstance application)
        {
            var key = application?.VisaType?.LocalizationKey;
            if (string.IsNullOrWhiteSpace(key))
            {
                data.Remove(PdfVisaDegreeChoiceList.LocalizationKeyDataKey);
                return;
            }

            data[PdfVisaDegreeChoiceList.LocalizationKeyDataKey] = key.Trim();
        }

        /// <summary>
        /// Address 1 is the stay region and city. Address 2 fills a missing code when field 35 prints Address 2 first.
        /// </summary>
        private static PdfStayAddressFromFreeText.Codes ExtractStayCodes(
            string address1,
            string address2,
            string stayAddress,
            (IReadOnlyList<PdfStayAddressFromFreeText.Place> Regions, IReadOnlyList<PdfStayAddressFromFreeText.Place> Cities) catalog)
        {
            var fromAddress1 = PdfStayAddressFromFreeText.Extract(address1, catalog.Regions, catalog.Cities);
            if (!string.IsNullOrWhiteSpace(fromAddress1.RegionCode) && !string.IsNullOrWhiteSpace(fromAddress1.CityCode))
                return fromAddress1;

            var fromAddress2 = PdfStayAddressFromFreeText.Extract(address2, catalog.Regions, catalog.Cities);
            var fromStay = PdfStayAddressFromFreeText.Extract(stayAddress, catalog.Regions, catalog.Cities);
            return new PdfStayAddressFromFreeText.Codes(
                FirstCode(fromAddress1.RegionCode, fromAddress2.RegionCode, fromStay.RegionCode),
                FirstCode(fromAddress1.CityCode, fromAddress2.CityCode, fromStay.CityCode));
        }

        private static string? FirstCode(params string?[] codes)
        {
            foreach (var code in codes)
            {
                if (!string.IsNullOrWhiteSpace(code))
                    return code;
            }

            return null;
        }

        private static string FirstStayText(string? preferred, string? fallback)
        {
            var first = CaseAddressAutocomplete.NormalizeDisplay(preferred);
            return first.Length > 0 ? first : CaseAddressAutocomplete.NormalizeDisplay(fallback);
        }

        private static void SetInvitationStayField(
            Dictionary<string, object> data,
            string key,
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                data.Remove(key);
                return;
            }

            data[key] = NormalizePdfValue(value);
        }

        /// <summary>Writes a stay choice code and leaves the mapped code in place when Address 1 has no match.</summary>
        private static void SetInvitationStayCode(
            Dictionary<string, object> data,
            string key,
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return;

            data[key] = NormalizePdfValue(value);
        }

        private static object GetValueByPath(object obj, string path)
        {
            if (obj == null || string.IsNullOrEmpty(path)) return null;

            path = RewriteApplicationRoot(RewriteLegacyApplicationItemPropertyPath(path));

            object current = obj;
            foreach (string part in path.Split('.'))
            {
                if (current == null) return null;
                Type type = current.GetType();
                PropertyInfo info = FindInstanceProperty(type, part);
                if (info == null) return null;
                current = info.GetValue(current, null);
            }
            return current;
        }

        private static PropertyInfo FindInstanceProperty(Type type, string name)
        {
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
            {
                var declared = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (declared != null)
                    return declared;
            }

            return type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        }

        /// <summary>
        /// PDF property/expression mappings are skipped unless the same <see cref="ApplicationType"/> flags and
        /// linked objects that drive XAF <see cref="ApplicationRosterMergeLine"/> / <see cref="Application"/> visibility are satisfied
        /// (and required navigations are non-null where the path reads through them).
        /// </summary>
        private static bool IsPdfMappingSourceAllowed(
            ApplicationProfileInstance application,
            ApplicationRosterMergeLine item,
            PdfMappingMode mode,
            string propertyPath,
            string expression,
            ILogger logger,
            ICollection<string> pdfVisibilityGateNotes,
            PdfFormMappingDefinition mappingForNote)
        {
            if (mode == PdfMappingMode.Constant)
                return true;

            var source = mode == PdfMappingMode.Property ? propertyPath : expression;
            if (string.IsNullOrWhiteSpace(source))
                return mode != PdfMappingMode.Property;

            if (!PdfMappingSourceGate.IsAllowed(application, item, source))
            {
                logger?.LogDebug(
                    "PDF mapping: skipped (ApplicationType visibility or unset link): mode={Mode}, source='{Source}'.",
                    mode, source);
                if (pdfVisibilityGateNotes != null && mappingForNote != null)
                {
                    var desc = string.IsNullOrWhiteSpace(mappingForNote.Description)
                        ? "—"
                        : mappingForNote.Description.Trim();
                    pdfVisibilityGateNotes.Add(
                        $"PDF field '{mappingForNote.PdfFieldKey}' ({desc}): not filled on purpose — " +
                        "this rule matches data that is hidden for this application type or not linked on the form " +
                        "(same rules as the on-screen application).");
                }

                return false;
            }

            return true;
        }

        /// <summary>
        /// Registration/business-trip line fields were merged onto <see cref="ApplicationRosterMergeLine"/>; PDF mappings may
        /// still use <c>CurrentRegistration.*</c> or <c>CurrentBusinessTrip.*</c> from removed navigations.
        /// </summary>
        private static string RewriteLegacyApplicationItemPropertyPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return path;

            foreach (var prefix in new[] { "CurrentRegistration.", "CurrentBusinessTrip." })
            {
                if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return path[prefix.Length..];
            }

            return path;
        }

        /// <summary>
        /// PdfFormMapping still uses Application.* from the ApplicationItem era.
        /// The merge-line navigation is ApplicationProfileInstance.
        /// Do not apply this rewrite to visibility-gate source strings (they still match Application.*).
        /// </summary>
        private static string RewriteApplicationRoot(string path)
        {
            if (string.IsNullOrWhiteSpace(path)
                || !path.Contains("Application.", StringComparison.Ordinal))
            {
                return path;
            }

            return path.Replace("Application.", "ApplicationProfileInstance.", StringComparison.Ordinal);
        }

        private static class PdfMappingSourceGate
        {
            private static bool Token(string source, string token) =>
                !string.IsNullOrEmpty(source) && !string.IsNullOrEmpty(token) &&
                Regex.IsMatch(source, @"\b" + Regex.Escape(token) + @"\b", RegexOptions.CultureInvariant);

            private static bool AppSegment(ApplicationProfileInstance application, string source, string segmentAfterApplicationDot)
            {
                if (application == null)
                    return false;
                return source.IndexOf("Application." + segmentAfterApplicationDot, StringComparison.Ordinal) >= 0;
            }

            public static bool IsAllowed(ApplicationProfileInstance application, ApplicationRosterMergeLine item, string source)
            {
                if (application == null)
                    return false;

                source = RewriteLegacyApplicationItemPropertyPath(source);

                var t = application.ApplicationType;

                bool TypeOk(Func<ApplicationType, bool> show) => t != null && show(t);

                // --- Application.* (mirror Application.cs Appearance + non-null navigations) ---
                if (AppSegment(application, source, "Urgency"))
                {
                    if (!TypeOk(x => x.ShowUrgency) || application.Urgency == null)
                        return false;
                }

                if (AppSegment(application, source, "ProjectContract"))
                {
                    if (!TypeOk(x => x.ShowProjectContract) || application.ProjectContract == null)
                        return false;
                }

                if (AppSegment(application, source, "VisaPeriod"))
                {
                    if (!TypeOk(x => x.ShowVisaPeriod) || application.VisaPeriod == null)
                        return false;
                }

                if (AppSegment(application, source, "VisaCategory"))
                {
                    if (!TypeOk(x => x.ShowVisaCategory) || application.VisaCategory == null)
                        return false;
                }

                if (AppSegment(application, source, "VisaType"))
                {
                    if (!TypeOk(x => x.ShowVisaType) || application.VisaType == null)
                        return false;
                }

                if (AppSegment(application, source, "MigrationService"))
                {
                    if (!TypeOk(x => x.ShowMigrationService) || application.MigrationService == null)
                        return false;
                }

                if (AppSegment(application, source, "BusinessTripStartDate")
                    || AppSegment(application, source, "BusinessTripEndDate")
                    || AppSegment(application, source, "BusinessTripPurpose"))
                {
                    if (!TypeOk(x => x.ShowBusinessTrips))
                        return false;
                }

                if (AppSegment(application, source, "MovementPermitLocation"))
                {
                    if (!TypeOk(x => x.ShowMovementPermitLocation)
                        || string.IsNullOrWhiteSpace(application.MovementPermitLocation))
                        return false;
                }

                if (AppSegment(application, source, "BorderZoneLocation"))
                {
                    if (!TypeOk(x => x.ShowBorderZoneLocation)
                        || BorderZoneSelectionHelper.IsNoneValue(application.BorderZoneLocation))
                        return false;
                }

                if (AppSegment(application, source, "FromCity"))
                {
                    if (!TypeOk(x => x.ShowFromCity) || application.FromCity == null)
                        return false;
                }

                if (AppSegment(application, source, "ToCity"))
                {
                    if (!TypeOk(x => x.ShowToCity) || application.ToCity == null)
                        return false;
                }

                if (AppSegment(application, source, "ApplicationType"))
                {
                    if (application.ApplicationType == null)
                        return false;
                }

                if (item == null)
                    return false;

                // --- ApplicationRosterMergeLine: employee-only fields (no ApplicationType flag; mirror ApplyCurrentFieldsFromSelectedPerson) ---
                if (Token(source, "CurrentPositionHistory"))
                {
                    if (item.Person?.IsEmployee != true)
                        return false;
                }

                if (Token(source, "PreviousPassport"))
                {
                    if (!TypeOk(x => x.ShowPreviousPassport) || item.PreviousPassport == null)
                        return false;
                }

                // PreviousVisa removed from ApplicationRosterMergeLine; token is not supported.
                if (Token(source, "PreviousVisa"))
                    return false;

                if (Token(source, "CurrentVisaId") || Token(source, "CurrentVisa"))
                {
                    if (!TypeOk(x => x.ShowCurrentVisa) || item.CurrentVisa == null)
                        return false;
                }

                if (Token(source, "PreviousWorkPermitItem") || Token(source, "CurrentWorkPermitItem"))
                {
                    if (!TypeOk(x => x.ShowCurrentWorkPermitItem) || item.Person?.IsEmployee != true)
                        return false;
                }

                if (Token(source, "PreviousWorkPermitItem") && item.PreviousWorkPermitItem == null)
                    return false;

                if (Token(source, "CurrentWorkPermitItem") && item.CurrentWorkPermitItem == null)
                    return false;

                if (Token(source, "CurrentInvitationItem"))
                {
                    if (!TypeOk(x => x.ShowCurrentInvitationItem) || item.CurrentInvitationItem == null)
                        return false;
                }

                if (Token(source, "PreviousInvitationItem"))
                {
                    if (!TypeOk(x => x.ShowPreviousInvitationItem) || item.PreviousInvitationItem == null)
                        return false;
                }

                if (Token(source, "CurrentAddressOfResidence"))
                {
                    if (!TypeOk(x => x.ShowCurrentAddressOfResidence) || item.CurrentAddressOfResidence == null)
                        return false;
                }

                if (Token(source, "CurrentRegistration"))
                {
                    if (!TypeOk(x => x.ShowRegistrations))
                        return false;
                }

                if (Token(source, "MovementRecord") || Token(source, "TravelDate"))
                {
                    if (!TypeOk(x => x.ShowRegistrations) || !item.TravelDate.HasValue)
                        return false;
                }

                if (Token(source, "BusinessTripAddress"))
                {
                    if (!TypeOk(x => x.ShowBusinessTrips) || !item.IsBusinessTripAddressValid)
                        return false;
                }

                if (Token(source, "CurrentMedicalRecord"))
                {
                    if (!TypeOk(x => x.ShowCurrentMedicalRecord) || item.CurrentMedicalRecord == null)
                        return false;
                }

                if (Token(source, "CurrentEducation"))
                {
                    if (!TypeOk(x => x.ShowCurrentEducation) || item.CurrentEducation == null)
                        return false;
                }

                if (Token(source, "Pdf_EducationPlaceOfStudy"))
                {
                    if (!TypeOk(x => x.ShowCurrentEducation) || item.CurrentEducation == null)
                        return false;
                }

                if (Token(source, "CurrentPassport") && item.CurrentPassport == null)
                    return false;

                // --- ApplicationRosterMergeLine status columns (mirror ApplicationRosterMergeLine Appearance) ---
                if (Token(source, "InvitationItemIsIssued") && !TypeOk(x => x.ShowInvitationItemIsIssued))
                    return false;
                if (Token(source, "WorkPermitItemIsIssued") && !TypeOk(x => x.ShowWorkPermitItemIsIssued))
                    return false;
                if (Token(source, "RejectionIssued") && !TypeOk(x => x.ShowRejectionIssued))
                    return false;
                if (Token(source, "VisaIssued") && !TypeOk(x => x.ShowVisaIssued))
                    return false;
                if (Token(source, "InvitationItemIsCancelled") && !TypeOk(x => x.ShowInvitationItemIsCancelled))
                    return false;
                if (Token(source, "InvitationItemIsChanged") && !TypeOk(x => x.ShowInvitationItemIsChanged))
                    return false;
                if (Token(source, "WorkPermitItemIsChanged") && !TypeOk(x => x.ShowWorkPermitItemIsChanged))
                    return false;
                if (Token(source, "VisaIsCancelled") && !TypeOk(x => x.ShowVisaIsCancelled))
                    return false;
                if (Token(source, "VisaIsChanged") && !TypeOk(x => x.ShowVisaIsChanged))
                    return false;
                if (Token(source, "IsCancelled") && !TypeOk(x => x.ShowWorkPermitItemIsCancelled))
                    return false;

                return true;
            }
        }
    }

    public class PdfFormMappingDefinition
    {
        public string PdfFieldKey { get; set; }
        public string Description { get; set; }
        public PdfMappingMode MappingMode { get; set; }
        public string PropertyPath { get; set; }
        public string Expression { get; set; }
        public string ConstantValue { get; set; }
    }
}