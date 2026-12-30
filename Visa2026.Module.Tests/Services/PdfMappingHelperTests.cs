using System;
using System.Collections.Generic;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PdfMappingHelperTests
{
    [Fact]
    public void FinalizeMappings_AssignsCitizenshipAndBirthCountryToPrintedLabels()
    {
        var mappings = PdfMappingHelper.FinalizeMappings(Array.Empty<PdfFormMappingDefinition>());

        var citizenship = mappings.Single(m => m.PdfFieldKey == "topmostSubform[0].Page1[0]._06[0]");
        var birthCountry = mappings.Single(m => m.PdfFieldKey == "topmostSubform[0].Page1[0]._07[0]");

        Assert.Equal("Person.Nationality.Code", citizenship.PropertyPath);
        Assert.Equal("Person.CountryOfBirth.Code", birthCountry.PropertyPath);

        var lastVisa = mappings.Single(m => m.PdfFieldKey == "topmostSubform[0].Page2[0]._30[0]");
        Assert.Equal("Pdf_LastIssuedVisaSummary", lastVisa.PropertyPath);
    }

    [Fact]
    public void LastIssuedVisaSummary_JoinsDegreeTypeNumberAndValidity()
    {
        var text = PdfLastIssuedVisaText.Format(new Visa
        {
            VisaNumber = "A1",
            IssueDate = new DateTime(2024, 1, 1),
            StartDate = new DateTime(2024, 1, 1),
            ExpirationDate = new DateTime(2024, 6, 1),
            VisaType = new VisaType { NameTm = "BS1" },
            VisaCategory = new VisaCategory { NameTm = "iki gezeklik" },
        });

        Assert.Equal("BS1, iki gezeklik, A1, 01.01.2024-01.06.2024", text);
    }

    [Fact]
    public void MapApplicationData_FillsPersonNameFromMergeLine()
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationType = new ApplicationType { PdfForm_Code = 3 },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { FirstName = "Gabriel", LastName = "Silva" },
        };
        var data = new Dictionary<string, object>();
        var mappings = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = "_03",
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "Person.FirstName",
                Description = "First Name",
            },
            new()
            {
                PdfFieldKey = "_01",
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "Person.LastName",
                Description = "Last Name",
            },
        };

        PdfMappingHelper.MapApplicationData(data, application, item, objectSpace: null, logger: null, mappings);

        Assert.Equal("GABRIEL", data["_03"]);
        Assert.Equal("SILVA", data["_01"]);
    }

    [Fact]
    public void MapApplicationData_RewritesApplicationRootToProfileInstance()
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationType = new ApplicationType { PdfForm_Code = 3 },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { FirstName = "Gabriel" },
        };
        var data = new Dictionary<string, object>();
        var mappings = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = "L01",
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "Application.ApplicationType.PdfForm_Code",
                Description = "Visa operation type",
            },
        };

        PdfMappingHelper.MapApplicationData(data, application, item, objectSpace: null, logger: null, mappings);

        Assert.Equal(3, data["L01"]);
    }

    [Fact]
    public void MapApplicationData_FillsLinkedPassportNumber()
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationType = new ApplicationType { PdfForm_Code = 3 },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { FirstName = "Gabriel" },
            CurrentPassport = new Passport { PassportNumber = "S0047600" },
        };
        var data = new Dictionary<string, object>();
        var mappings = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = "_11",
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentPassport.PassportNumber",
                Description = "Passport Number",
            },
        };

        PdfMappingHelper.MapApplicationData(data, application, item, objectSpace: null, logger: null, mappings);

        Assert.Equal("S0047600", data["_11"]);
    }

    [Fact]
    public void FinalizeMappings_AddsPersonAndPassportWhenDatabaseEmpty()
    {
        var mappings = PdfMappingHelper.FinalizeMappings(Array.Empty<PdfFormMappingDefinition>());
        var application = new ApplicationProfileInstance
        {
            ApplicationType = new ApplicationType { PdfForm_Code = 2 },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { FirstName = "Gabriel", LastName = "Silva" },
            CurrentPassport = new Passport { PassportNumber = "S0047600" },
        };
        var data = new Dictionary<string, object>();

        PdfMappingHelper.MapApplicationData(data, application, item, objectSpace: null, logger: null, mappings);

        Assert.Equal("SILVA", data["topmostSubform[0].Page1[0]._01[0]"]);
        Assert.Equal("GABRIEL", data["topmostSubform[0].Page1[0]._03[0]"]);
        Assert.Equal("S0047600", data["topmostSubform[0].Page1[0]._11[0]"]);
        Assert.Equal(2, data["topmostSubform[0].Page1[0].L01[0]"]);
    }

    [Fact]
    public void FinalizeMappings_OverwritesStalePersonPathOnSameFieldKey()
    {
        var stale = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = "topmostSubform[0].Page1[0]._01[0]",
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "ApplicationItem.Person.LastName",
                Description = "stale",
            },
        };

        var mappings = PdfMappingHelper.FinalizeMappings(stale);
        var lastName = mappings.Single(m => m.PdfFieldKey == "topmostSubform[0].Page1[0]._01[0]");

        Assert.Equal("Person.LastName", lastName.PropertyPath);
        Assert.Equal(PdfMappingMode.Property, lastName.MappingMode);
    }

    [Fact]
    public void TryGetValue_MatchesFullPathToShortXfaName()
    {
        var data = new Dictionary<string, object>
        {
            ["topmostSubform[0].Page1[0]._03[0]"] = "GABRIEL",
        };

        Assert.True(PdfXfaFieldValueLookup.TryGetValue(data, "_03", out var value));
        Assert.Equal("GABRIEL", value);
        Assert.True(PdfXfaFieldValueLookup.TryGetValue(data, "_03[0]", out value));
        Assert.Equal("GABRIEL", value);
        Assert.Equal("_03", PdfXfaFieldValueLookup.LocalName("topmostSubform[0].Page1[0]._03[0]"));
    }

    [Fact]
    public void MapApplicationData_UsesAddress1WhenRequireAddress1()
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationType = new ApplicationType { ShowCurrentAddressOfResidence = true },
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
            Address1DefaultText = "Ahal welaýatynyň Gökdepe etraby, YYLDYZ MYHMANHANASY",
            Address2DefaultText = "Jaý 4",
            Address1 = new AddressOfResidence
            {
                Region = new Region { PdfForm_Code = "LB" },
                City = new City { PdfForm_Code = "LB" },
                FullAddress = "Catalog street that must not be used",
            },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            CurrentAddressOfResidence = new AddressOfResidence
            {
                Region = new Region { PdfForm_Code = "DZ" },
                City = new City { PdfForm_Code = "DZ" },
                FullAddress = "Residence street",
            },
        };
        var data = new Dictionary<string, object>();
        var mappings = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = PdfMappingHelper.InvitationStayRegionKey,
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentAddressOfResidence.Region.PdfForm_Code",
            },
            new()
            {
                PdfFieldKey = PdfMappingHelper.InvitationStayCityKey,
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentAddressOfResidence.City.PdfForm_Code",
            },
            new()
            {
                PdfFieldKey = PdfMappingHelper.InvitationStayAddressKey,
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentAddressOfResidence.FullAddress",
            },
        };

        PdfMappingHelper.MapApplicationData(data, application, item, objectSpace: null, logger: null, mappings);

        Assert.Equal("AH", data[PdfMappingHelper.InvitationStayRegionKey]);
        Assert.Equal("AH47", data[PdfMappingHelper.InvitationStayCityKey]);
        Assert.Equal(
            "JAY 4, AHAL WELAYATYNYN GOKDEPE ETRABY, YYLDYZ MYHMANHANASY",
            data[PdfMappingHelper.InvitationStayAddressKey]);
    }

    [Fact]
    public void MapApplicationData_Address2Optional_Field35IsAddress1Only()
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
            Address1DefaultText = "Aşgabat şäheri, 10 ýyl köçesi",
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
        };
        var data = new Dictionary<string, object>
        {
            [PdfMappingHelper.InvitationStayRegionKey] = "LB",
            [PdfMappingHelper.InvitationStayCityKey] = "LB26",
        };

        PdfMappingHelper.MapApplicationData(data, application, item, objectSpace: null, logger: null, mappings: Array.Empty<PdfFormMappingDefinition>());

        Assert.Equal("AS", data[PdfMappingHelper.InvitationStayRegionKey]);
        Assert.Equal("AS69", data[PdfMappingHelper.InvitationStayCityKey]);
        Assert.Equal("ASGABAT SAHERI, 10 YYL KOCESI", data[PdfMappingHelper.InvitationStayAddressKey]);
    }

    [Fact]
    public void MapApplicationData_WorkPermitForm_KeepsPositionTextAndFoldsStayAddress()
    {
        const string position = "Turbina (LM6000) tehniki hyzmat we abatlaýyş işleri boýunça gözegçi";
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
            Address1DefaultText = "Aşgabat şäheri, 10 ýyl köçesi",
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { IsEmployee = true },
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

        Assert.Equal("TURBINA (LM6000) TEHNIKI HYZMAT WE ABATLAÝYŞ IŞLERI BOÝUNÇA GÖZEGÇI", data[PdfMappingHelper.WorkPositionKey]);
        Assert.Equal("ASGABAT SAHERI, 10 YYL KOCESI", data[PdfMappingHelper.InvitationStayAddressKey]);
    }

    [Fact]
    public void MapApplicationData_WorkPermitForm_StayFieldsFromPersonAddress1Only()
    {
        const string address1 = "Balkan welaýatynyň, Türkmenbaşy etraby, T-başy-Garabogaz awtomobil ýol-ň 6-7-nji km.günbatar tarapynda ýerleşýän Çalyk Enerji UÝJ";
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
            Address1DefaultText = "Aşgabat şäheri, 10 ýyl köçesi",
            Address2DefaultText = "Jaý 4",
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Address1Text = address1,
            Address2Text = "Jaý 9",
        };
        var data = new Dictionary<string, object>();

        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings: Array.Empty<PdfFormMappingDefinition>(),
            formVariant: ApplicationFormVariant.WorkPermit);

        Assert.Equal("BN", data[PdfMappingHelper.InvitationStayRegionKey]);
        Assert.Equal("BN15", data[PdfMappingHelper.InvitationStayCityKey]);
        Assert.Equal(
            "JAY 9, BALKAN WELAYATYNYN, TURKMENBASY ETRABY, T-BASY-GARABOGAZ AWTOMOBIL YOL-N 6-7-NJI KM.GUNBATAR TARAPYNDA YERLESYAN CALYK ENERJI UYJ",
            data[PdfMappingHelper.InvitationStayAddressKey]);
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void MapApplicationData_Field35KeepsRegionAndCityFromLinkedAddresses(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = false },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Address1Text = "Mary welaýatynyň, Mary etraby, Şatlyk Gurbandurdy ýolunyň 57 km. Ýerleşýän Çalyk Enerji UÝJ",
            Address2Text = "Mary welaýatynyň, Serhetabat etraby",
            CurrentAddressOfResidence = new AddressOfResidence
            {
                Region = new Region { PdfForm_Code = "MR" },
                City = new City { PdfForm_Code = "MR" },
                FullAddress = "Şatlyk Gurbandurdy ýolunyň 57 km. Ýerleşýän Çalyk Enerji UÝJ",
            },
        };
        var data = new Dictionary<string, object>();
        var mappings = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = PdfMappingHelper.InvitationStayAddressKey,
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentAddressOfResidence.FullAddress",
            },
        };

        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings,
            formVariant: variant);

        Assert.Equal(
            "MARY WELAYATYNYN, SERHETABAT ETRABY, MARY WELAYATYNYN, MARY ETRABY, SATLYK GURBANDURDY YOLUNYN 57 KM. YERLESYAN CALYK ENERJI UYJ",
            data[PdfMappingHelper.InvitationStayAddressKey]);
        Assert.Equal("MR", data[PdfMappingHelper.InvitationStayRegionKey]);
        Assert.Equal("MR36", data[PdfMappingHelper.InvitationStayCityKey]);
    }

    [Theory]
    [InlineData("Ahal welaýatynyň, Akbugdaý etraby, aýlow awtomobil ýolunyň", "AH", "AH48")]
    [InlineData("Aşgabat, Ahal wel, Akbugdaý etr, aýlow awtomobil ýolunyň", "AH", "AH48")]
    public void Extract_ReadsRegionAndCityFromAddress1(string address1, string region, string city)
    {
        var codes = PdfStayAddressFromFreeText.Extract(address1);
        Assert.Equal(region, codes.RegionCode);
        Assert.Equal(city, codes.CityCode);
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void MapApplicationData_Fields33And34ComeFromAddress1(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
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

        Assert.Equal("AH", data[PdfMappingHelper.InvitationStayRegionKey]);
        Assert.Equal("AH48", data[PdfMappingHelper.InvitationStayCityKey]);
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void MapApplicationData_Fields33And34ComeFromAddress1WhenRequireAddress1IsOff(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = false },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Address1Text = "Ahal welaýatynyň, Akbugdaý etraby, aýlow awtomobil ýolunyň",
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

        Assert.Equal("AH", data[PdfMappingHelper.InvitationStayRegionKey]);
        Assert.Equal("AH48", data[PdfMappingHelper.InvitationStayCityKey]);
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void MapApplicationData_Fields33And34ComeFromAddress2WhenAddress1HasNoPlace(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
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

        Assert.Equal("AH", data[PdfMappingHelper.InvitationStayRegionKey]);
        Assert.Equal("AH48", data[PdfMappingHelper.InvitationStayCityKey]);
        Assert.StartsWith("ASGABAT, AHAL WEL, AKBUGDAY ETR,", data[PdfMappingHelper.InvitationStayAddressKey]?.ToString());
    }

    [Fact]
    public void MapApplicationData_KeepsMappedStayCodesWhenAddress1HasNoPlace()
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationType = new ApplicationType { ShowCurrentAddressOfResidence = true },
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Address1Text = "aýlow awtomobil ýolunyň",
            CurrentAddressOfResidence = new AddressOfResidence
            {
                Region = new Region { PdfForm_Code = "AH" },
                City = new City { PdfForm_Code = "AH48" },
            },
        };
        var data = new Dictionary<string, object>();
        var mappings = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = PdfMappingHelper.InvitationStayRegionKey,
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentAddressOfResidence.Region.PdfForm_Code",
            },
            new()
            {
                PdfFieldKey = PdfMappingHelper.InvitationStayCityKey,
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentAddressOfResidence.City.PdfForm_Code",
            },
        };

        PdfMappingHelper.MapApplicationData(data, application, item, objectSpace: null, logger: null, mappings);

        Assert.Equal("AH", data[PdfMappingHelper.InvitationStayRegionKey]);
        Assert.Equal("AH48", data[PdfMappingHelper.InvitationStayCityKey]);
    }

    [Fact]
    public void MapApplicationData_StandardForm_UppercasesPositionWithSingleLetters()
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

        Assert.Equal("ABATLAYYS ISLERI BOYUNCA GOZEGCI", data[PdfMappingHelper.WorkPositionKey]);
    }

    [Fact]
    public void MapApplicationData_KeepsAddressOfResidenceWhenInvitationAddressIsOff()
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationType = new ApplicationType { ShowCurrentAddressOfResidence = true },
#pragma warning disable CS0618
            ApplicationProfile = new ApplicationProfile { RequireInvitationAddress = false },
#pragma warning restore CS0618
            InvitationAddress = new InvitationAddress
            {
                Region = new Region { PdfForm_Code = "AH" },
            },
        };
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            CurrentAddressOfResidence = new AddressOfResidence
            {
                Region = new Region { PdfForm_Code = "LB" },
            },
        };
        var data = new Dictionary<string, object>();
        var mappings = new List<PdfFormMappingDefinition>
        {
            new()
            {
                PdfFieldKey = PdfMappingHelper.InvitationStayRegionKey,
                MappingMode = PdfMappingMode.Property,
                PropertyPath = "CurrentAddressOfResidence.Region.PdfForm_Code",
            },
        };

        PdfMappingHelper.MapApplicationData(data, application, item, objectSpace: null, logger: null, mappings);

        Assert.Equal("LB", data[PdfMappingHelper.InvitationStayRegionKey]);
    }

    [Fact]
    public void MapApplicationData_FillsSurnameAtBirth_ForAMarriedWoman()
    {
        var data = MapSurname("Aýal", "female", "Öýlenen", "married", "Garaşşyýewa");

        Assert.Equal("GARASSYYEWA", data[PdfMappingHelper.PreviousSurnameKey]);
    }

    [Fact]
    public void MapApplicationData_OmitsSurnameAtBirth_ForAMarriedMan()
    {
        var data = MapSurname("Erkek", "male", "Öýlenen", "married", "Karan");

        Assert.False(data.ContainsKey(PdfMappingHelper.PreviousSurnameKey));
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void MapApplicationData_PrintsLinkedRecordsRequestedLocations(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance();
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { IsEmployee = true },
            RequestedBorderZoneLocation = "Garabogaz şäheri",
            RequestedWorkPermitLocation = "Mary welayatynyň, Mary şäheri, Marguş myhmanhanasy",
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

        Assert.Equal("GARABOGAZ SAHERI", data[PdfMappingHelper.RequestedBorderZoneKey]);
        Assert.Equal(
            "MARY WELAYATYNYN, MARY SAHERI, MARGUS MYHMANHANASY",
            data[PdfMappingHelper.RequestedWorkPermitLocationKey]);
    }

    [Fact]
    public void MapApplicationData_LeavesRequestedLocationFieldsEmptyWhenLinkedRecordsAreBlank()
    {
        var application = new ApplicationProfileInstance();
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person { IsEmployee = true },
            RequestedBorderZoneLocation = "Ýok",
            RequestedWorkPermitLocation = "  ",
        };
        var data = new Dictionary<string, object>();

        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings: Array.Empty<PdfFormMappingDefinition>());

        Assert.False(data.ContainsKey(PdfMappingHelper.RequestedBorderZoneKey));
        Assert.False(data.ContainsKey(PdfMappingHelper.RequestedWorkPermitLocationKey));
    }

    [Theory]
    [InlineData(ApplicationFormVariant.Standard)]
    [InlineData(ApplicationFormVariant.WorkPermit)]
    public void MapApplicationData_PacksFamilyMembersLeftToRightOnItem18(ApplicationFormVariant variant)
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

        Assert.Equal(
            "AYALY MAYA BHIMRAO HANVATE 01.01.1994 IND., GYZY KRIRIKA BHIMRAO HANVATE 26.12.2014 IND., OGLY ADVIKA BHIMRAO HANVATE 04.10.2017 IND.",
            data[PdfFormMappingFamilyFieldKeys.Line1Key]);
        Assert.False(data.ContainsKey(PdfFormMappingFamilyFieldKeys.Line2Key));
        Assert.False(data.ContainsKey(PdfFormMappingFamilyFieldKeys.Line3Key));
    }

    [Fact]
    public void MapApplicationData_StandardForm_PrintsUnderageParentsAndStayAddress()
    {
        var data = MapUnderageParents(ApplicationFormVariant.Standard);

        Assert.Equal(
            "KAKASY SONER TEMURHAN 28.05.1989, EJESI DILEK TEMURHAN 18.10.1989, TUR.",
            data[PdfMappingHelper.UnderageParentsLineKey]);
        var stayAddress = data[PdfMappingHelper.InvitationStayAddressKey]?.ToString();
        Assert.False(string.IsNullOrWhiteSpace(stayAddress));
        Assert.Equal(
            "KAKASY SONER TEMURHAN 28.05.1989, EJESI DILEK TEMURHAN 18.10.1989, TUR., " + stayAddress,
            data[PdfMappingHelper.UnderageParentsDetailKey]?.ToString());
    }

    [Fact]
    public void MapApplicationData_WorkPermitForm_DoesNotPrintUnderageParents()
    {
        var data = MapUnderageParents(ApplicationFormVariant.WorkPermit);

        Assert.False(data.ContainsKey(PdfMappingHelper.UnderageParentsLineKey));
        Assert.False(data.ContainsKey(PdfMappingHelper.UnderageParentsDetailKey));
    }

    private static Dictionary<string, object> MapUnderageParents(ApplicationFormVariant variant)
    {
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequireAddress1 = true },
        };
        var child = new Person
        {
            DateOfBirth = new DateTime(2014, 9, 12),
            UnderageParentInformation = "KAKASY Soner Temurhan 28.05.1989, EJESI Dilek Temurhan 18.10.1989, TUR.",
        };
        PersonRoleHelper.ApplyRole(child, PersonRecordRole.FamilyMember);
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = child,
            Address1Text = "Aşgabat şäheriniň 1971-nji köçesi",
        };
        var data = new Dictionary<string, object>();
        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings: new List<PdfFormMappingDefinition>(),
            formVariant: variant);
        return data;
    }

    private static Dictionary<string, object> MapSurname(
        string genderCode,
        string genderKey,
        string maritalCode,
        string maritalKey,
        string previousSurname)
    {
        var application = new ApplicationProfileInstance();
        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = application,
            Person = new Person
            {
                PreviousSurname = previousSurname,
                Gender = new Gender { Code = genderCode, LocalizationKey = genderKey },
                MaritalStatus = new MaritalStatus { Code = maritalCode, LocalizationKey = maritalKey },
            },
        };
        var data = new Dictionary<string, object>();
        PdfMappingHelper.MapApplicationData(
            data,
            application,
            item,
            objectSpace: null,
            logger: null,
            mappings: new List<PdfFormMappingDefinition>
            {
                new()
                {
                    PdfFieldKey = PdfMappingHelper.PreviousSurnameKey,
                    MappingMode = PdfMappingMode.Property,
                    PropertyPath = "Person.PreviousSurname",
                },
            });
        return data;
    }
}