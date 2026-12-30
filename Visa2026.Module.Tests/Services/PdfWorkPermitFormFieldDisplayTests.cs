using System.Collections.Generic;
using System.IO;
using System.Xml;
using Spire.Pdf;
using Spire.Pdf.Widget;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PdfWorkPermitFormFieldDisplayTests
{
    [Fact]
    public void FillForm_WorkPermit_KeepsPositionTextAndFoldsStayAddress()
    {
        const string position = "Turbina (LM6000) tehniki hyzmat we abatlaýyş işleri boýunça gözegçi";
        const string address1 = "Balkan welaýatynyň, Türkmenbaşy etraby, T-başy-Garabogaz awtomobil ýol-ň 6-7-nji km.günbatar tarapynda ýerleşýän Çalyk Enerji UÝJ";
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { IsEmployee = true },
            Address1Text = address1,
            CurrentPositionHistory = new EmployeePositionHistory
            {
                Position = new Position { NameTm = position },
            },
        };
        var data = new Dictionary<string, object>();
        var mappings = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = PdfMappingHelper.WorkPositionKey,
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentPositionHistory.Position.NameTm",
            },
        };

        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings,
            formVariant: ApplicationFormVariant.WorkPermit);

        var templatePath = ApplicationFilledFormPdfGenerator.ResolveTemplatePath(
            "Resources/Visa_Application_TM_QR_08.pdf",
            ApplicationFormVariant.WorkPermit,
            out var temporaryPath);
        Assert.False(string.IsNullOrWhiteSpace(templatePath));

        try
        {
            var filler = new PdfFormFillerService(new CollectingLogger());
            using var output = new MemoryStream();
            filler.FillForm(templatePath!, output, data);
            output.Position = 0;

            var pdf = new PdfDocument();
            pdf.LoadFromStream(output);
            var form = (PdfFormWidget)pdf.Form;
            var datasets = form.XFAForm.XmlDatasets;

            Assert.Equal("TURBINA (LM6000) TEHNIKI HYZMAT WE ABATLAÝYŞ IŞLERI BOÝUNÇA GÖZEGÇI", NodeText(datasets, "_23"));
            Assert.Equal("BN", NodeText(datasets, "_33"));
            Assert.Equal("BN15", NodeText(datasets, "_34"));
            Assert.Equal(
                "BALKAN WELAYATYNYN, TURKMENBASY ETRABY, T-BASY-GARABOGAZ AWTOMOBIL YOL-N 6-7-NJI KM.GUNBATAR TARAPYNDA YERLESYAN CALYK ENERJI UYJ",
                NodeText(datasets, "_35"));
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(temporaryPath) && File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void FillForm_PrintsLinkedRecordsRequestedLocations(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance();
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { IsEmployee = true },
            RequestedBorderZoneLocation = "Garabogaz şäheri",
            RequestedWorkPermitLocation = "Mary şäheri",
        };
        var data = new Dictionary<string, object>();
        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings: Array.Empty<PdfFormMappingDefinition>(),
            formVariant: variant);

        var templatePath = ApplicationFilledFormPdfGenerator.ResolveTemplatePath(
            "Resources/Visa_Application_TM_QR_08.pdf",
            variant,
            out var temporaryPath);
        Assert.False(string.IsNullOrWhiteSpace(templatePath));

        try
        {
            var filler = new PdfFormFillerService(new CollectingLogger());
            using var output = new MemoryStream();
            filler.FillForm(templatePath!, output, data);
            output.Position = 0;

            var pdf = new PdfDocument();
            pdf.LoadFromStream(output);
            var form = (PdfFormWidget)pdf.Form;
            var datasets = form.XFAForm.XmlDatasets;
            Assert.Equal("GARABOGAZ SAHERI", NodeText(datasets, "_31"));
            Assert.Equal("MARY SAHERI", NodeText(datasets, "_38"));
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(temporaryPath) && File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void FillForm_PacksFamilyMembersLeftToRightOnItem18(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance();
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person
            {
                IsEmployee = true,
                VisaApplicationFamilyMembersText =
                    "Maya Bhimrao Hanvate; 01.01.1994; aýaly; IND" + "\n" +
                    "Kririka Bhimrao Hanvate; 26.12.2014; gyzy; IND" + "\n" +
                    "Advika Bhimrao Hanvate; 04.10.2017; ogly; IND",
            },
        };
        var data = new Dictionary<string, object>();
        var mappings = PdfMappingHelper.FinalizeMappings(Array.Empty<PdfFormMappingDefinition>());
        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings,
            formVariant: variant);

        var templatePath = ApplicationFilledFormPdfGenerator.ResolveTemplatePath(
            "Resources/Visa_Application_TM_QR_08.pdf",
            variant,
            out var temporaryPath);
        Assert.False(string.IsNullOrWhiteSpace(templatePath));

        try
        {
            var filler = new PdfFormFillerService(new CollectingLogger());
            using var output = new MemoryStream();
            filler.FillForm(templatePath!, output, data);
            output.Position = 0;

            var pdf = new PdfDocument();
            pdf.LoadFromStream(output);
            var form = (PdfFormWidget)pdf.Form;
            var datasets = form.XFAForm.XmlDatasets;
            Assert.Equal(
                "AYALY MAYA BHIMRAO HANVATE 01.01.1994 IND., GYZY KRIRIKA BHIMRAO HANVATE 26.12.2014 IND., OGLY ADVIKA BHIMRAO HANVATE 04.10.2017 IND.",
                NodeText(datasets, "_181"));
            Assert.Equal(string.Empty, NodeText(datasets, "_182"));
            Assert.Equal(string.Empty, NodeText(datasets, "_183"));
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(temporaryPath) && File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void FillForm_Field35KeepsRegionAndCityFromLinkedAddresses(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = false },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { IsEmployee = true },
            Address1Text = "Mary welaýatynyň, Mary etraby, Şatlyk Gurbandurdy ýolunyň 57 km. Ýerleşýän Çalyk Enerji UÝJ",
            Address2Text = "Mary welaýatynyň, Serhetabat etraby",
        };
        var data = new Dictionary<string, object>();
        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings: Array.Empty<PdfFormMappingDefinition>(),
            formVariant: variant);

        var templatePath = ApplicationFilledFormPdfGenerator.ResolveTemplatePath(
            "Resources/Visa_Application_TM_QR_08.pdf",
            variant,
            out var temporaryPath);
        Assert.False(string.IsNullOrWhiteSpace(templatePath));

        try
        {
            var filler = new PdfFormFillerService(new CollectingLogger());
            using var output = new MemoryStream();
            filler.FillForm(templatePath!, output, data);
            output.Position = 0;

            var pdf = new PdfDocument();
            pdf.LoadFromStream(output);
            var form = (PdfFormWidget)pdf.Form;
            Assert.Equal(
                "MARY WELAYATYNYN, SERHETABAT ETRABY, MARY WELAYATYNYN, MARY ETRABY, SATLYK GURBANDURDY YOLUNYN 57 KM. YERLESYAN CALYK ENERJI UYJ",
                NodeText(form.XFAForm.XmlDatasets, "_35"));
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(temporaryPath) && File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void FillForm_Fields33And34ComeFromAddress1(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { IsEmployee = true },
            Address1Text = "Aşgabat, Ahal wel, Akbugdaý etr, aýlow awtomobil ýolunyň D/G-G/D tarapynda ýerleşýän Çalyk Enerji UÝJ",
        };
        var data = new Dictionary<string, object>();
        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings: Array.Empty<PdfFormMappingDefinition>(),
            formVariant: variant);

        var templatePath = ApplicationFilledFormPdfGenerator.ResolveTemplatePath(
            "Resources/Visa_Application_TM_QR_08.pdf",
            variant,
            out var temporaryPath);
        Assert.False(string.IsNullOrWhiteSpace(templatePath));

        try
        {
            var filler = new PdfFormFillerService(new CollectingLogger());
            using var output = new MemoryStream();
            filler.FillForm(templatePath!, output, data);
            output.Position = 0;

            var pdf = new PdfDocument();
            pdf.LoadFromStream(output);
            var form = (PdfFormWidget)pdf.Form;
            var datasets = form.XFAForm.XmlDatasets;
            Assert.Equal("AH", NodeText(datasets, "_33"));
            Assert.Equal("AH48", NodeText(datasets, "_34"));
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(temporaryPath) && File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void FillForm_Fields33And34ComeFromAddress2WhenAddress1HasNoPlace(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { IsEmployee = true },
            Address1Text = "aýlow awtomobil ýolunyň D/G-G/D tarapynda ýerleşýän Çalyk Enerji UÝJ",
            Address2Text = "Aşgabat, Ahal wel, Akbugdaý etr",
        };
        var data = new Dictionary<string, object>();
        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings: Array.Empty<PdfFormMappingDefinition>(),
            formVariant: variant);

        var templatePath = ApplicationFilledFormPdfGenerator.ResolveTemplatePath(
            "Resources/Visa_Application_TM_QR_08.pdf",
            variant,
            out var temporaryPath);
        Assert.False(string.IsNullOrWhiteSpace(templatePath));

        try
        {
            var filler = new PdfFormFillerService(new CollectingLogger());
            using var output = new MemoryStream();
            filler.FillForm(templatePath!, output, data);
            output.Position = 0;

            var pdf = new PdfDocument();
            pdf.LoadFromStream(output);
            var form = (PdfFormWidget)pdf.Form;
            var datasets = form.XFAForm.XmlDatasets;
            Assert.Equal("AH", NodeText(datasets, "_33"));
            Assert.Equal("AH48", NodeText(datasets, "_34"));
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(temporaryPath) && File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    [Fact]
    public void FillForm_Standard_FoldsPositionToSingleLetters()
    {
        var application = new ApplicationProfileInstance();
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { IsEmployee = true },
            CurrentPositionHistory = new EmployeePositionHistory
            {
                Position = new Position { NameTm = "abatlaýyş işleri boýunça gözegçi" },
            },
        };
        var data = new Dictionary<string, object>();
        var mappings = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = PdfMappingHelper.WorkPositionKey,
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentPositionHistory.Position.NameTm",
            },
        };

        PdfMappingHelper.MapApplicationData(data, application, item, objectSpace: null, logger: null, mappings);

        var templatePath = ApplicationFilledFormPdfGenerator.ResolveTemplatePath(
            "Resources/Visa_Application_TM_QR_08.pdf",
            out var temporaryPath);
        Assert.False(string.IsNullOrWhiteSpace(templatePath));

        try
        {
            var filler = new PdfFormFillerService(new CollectingLogger());
            using var output = new MemoryStream();
            filler.FillForm(templatePath!, output, data);
            output.Position = 0;

            var pdf = new PdfDocument();
            pdf.LoadFromStream(output);
            var form = (PdfFormWidget)pdf.Form;
            Assert.Equal("ABATLAYYS ISLERI BOYUNCA GOZEGCI", NodeText(form.XFAForm.XmlDatasets, "_23"));
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(temporaryPath) && File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static string NodeText(XmlNode datasets, string localName)
    {
        var value = datasets?.SelectSingleNode($"//*[local-name()='{localName}']");
        return value?.InnerText?.Trim() ?? string.Empty;
    }

    private sealed class CollectingLogger : Microsoft.Extensions.Logging.ILogger<PdfFormFillerService>
    {
        public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => false;

        public void Log<TState>(
            Microsoft.Extensions.Logging.LogLevel logLevel,
            Microsoft.Extensions.Logging.EventId eventId,
            TState state,
            Exception exception,
            Func<TState, Exception, string> formatter)
        {
        }
    }
}