# Learnings (append-only): PDF form mapping

Purpose: **XFA fill, PdfFormMapping rules, template, gates, converters** — not Document copies dialog layout.

**Read before every task:** skim **## Entries** (newest first).  
**Maturity:** [MATURITY.md](./MATURITY.md).

**Document copies UX / scan preview:** [visa2026-document-copies/learnings.md](../visa2026-document-copies/learnings.md).

**After a verified fix:** append one entry. **Do not** edit or delete prior entries.

```markdown
### YYYY-MM-DD — <short title> (mapping | gate | template | filler)

- **Symptom**:
- **Try**:
- **Test**:
- **Root cause**:
- **Fix**:
- **Prevent**:
- **Cross-skill**: pdf-form-mapping | document-copies | lookup-data | lifecycle-docker | —
```

---

## Entries

### 2026-12-30 — Fields 33 and 34 stay filled after field 35 uses Address 2 then Address 1 (mapping)

- **Symptom**: Work-permit preview for Yücel Akarslan on Çakylyk Almak `12/-2516` left fields 33 Boljak welaýaty and 34 Boljak etraby empty. Field 35 already printed `ASGABATS, AHAL WEL, AKBUGDAY ETR, AYLOW AWTOMOBIL YOL...`. The officer said those two fields had been filling.
- **Try**: The field 35 change kept the Address 1 lookup when `RequireAddress1` is on. Field 35 then printed Address 2 first. Extract still read Address 1 only, matched only full catalog names, and a failed match removed any region or city code already mapped from the linked residence.
- **Test**: `PdfMappingHelperTests.Extract_ReadsRegionAndCityFromAddress1`, `MapApplicationData_Fields33And34ComeFromAddress1`, `MapApplicationData_Fields33And34ComeFromAddress1WhenRequireAddress1IsOff`, `MapApplicationData_Fields33And34ComeFromAddress2WhenAddress1HasNoPlace`, `MapApplicationData_KeepsMappedStayCodesWhenAddress1HasNoPlace`, `PdfWorkPermitFormFieldDisplayTests.FillForm_Fields33And34ComeFromAddress1`, and `FillForm_Fields33And34ComeFromAddress2WhenAddress1HasNoPlace`. Both templates filled `_33` as `AH` and `_34` as `AH48`. 46 mapping and fill tests passed.
- **Root cause**: Fields 33 and 34 stopped showing after field 35 started with Address 2. The stay lookup missed `Ahal wel` and `Akbugdaý etr`, skipped Address 2, and cleared the mapped residence codes.
- **Fix**: Address 1 matching accepts the catalog name, the genitive, and the `wel` / `etr` / `şäher` abbreviations. Fields 33 and 34 read Address 1, then Address 2 when Address 1 has no place. A failed match leaves any code already mapped. This runs on both forms, including profiles with `RequireAddress1` off.
- **Prevent**: After field 35 prints Address 2 then Address 1, keep fields 33 and 34 filled from those same stay lines. Do not clear a mapped region or city code when the free text uses `wel` or `etr`.
- **Cross-skill**: pdf-form-mapping

### 2026-12-29 — Fields 33 and 34 from abbreviated Address 1 (mapping)

- **Symptom**: Work-permit application form fields 33 Boljak welaýaty and 34 Boljak etraby stayed empty. Field 35 already showed Address 1 as `ASGABATS, AHAL WEL, AKBUGDAY ETR, AYLOW AWTOMOBIL YOL...`.
- **Try**: Region and city extract matched only the full catalog names `Ahal welaýaty` and `Akbugdaý etraby`. Address 1 on that form used `Ahal wel` and `Akbugdaý etr`. A failed match then cleared the stay choice codes.
- **Test**: `PdfMappingHelperTests.Extract_ReadsRegionAndCityFromAddress1`, `MapApplicationData_Fields33And34ComeFromAddress1`, and `PdfWorkPermitFormFieldDisplayTests.FillForm_Fields33And34ComeFromAddress1`. Both templates filled `_33` as `AH` and `_34` as `AH48` from that abbreviated Address 1. Full `Ahal welaýatynyň, Akbugdaý etraby` still resolved to the same codes. 39 mapping and fill tests passed.
- **Root cause**: Address 1 abbreviations did not match the region and city catalog names, so fields 33 and 34 were left empty.
- **Fix**: Address 1 matching accepts the catalog name, the genitive, and the `wel` / `etr` / `şäher` abbreviations. Both forms read fields 33 and 34 from Address 1. A failed match leaves any code already mapped.
- **Prevent**: Infer 33 and 34 from Address 1, including `Ahal wel` and `Akbugdaý etr`. Do not clear those fields when the Address 1 text uses those abbreviations.
- **Cross-skill**: pdf-form-mapping

### 2026-12-29 — Field 35 keeps region and city from Address 1 and Address 2 (mapping)

- **Symptom**: Application form field 35 Boljak salgysy printed the linked residence street only. Region and city names were left off, even though fields 33 and 34 already showed them. On Wiza we Iş Rugsatnamasyny Uzaltmak, Ali Berk Doğan field 35 was `SATLYK GURBANDURDY YOLUNYN 57 KM...` while Linked Records Address 1 already held the full line.
- **Try**: That profile has `RequireAddress1` off, so fill skipped Address 1 and Address 2 and left the seed mapping `CurrentAddressOfResidence.FullAddress`. The work-permit form also dropped Address 2.
- **Test**: `PdfMappingHelperTests.MapApplicationData_Field35KeepsRegionAndCityFromLinkedAddresses`, `MapApplicationData_WorkPermitForm_StayFieldsFromPersonAddress1Only`, and `PdfWorkPermitFormFieldDisplayTests.FillForm_Field35KeepsRegionAndCityFromLinkedAddresses`. Both templates filled `_35` as `MARY WELAYATYNYN, SERHETABAT ETRABY, MARY WELAYATYNYN, MARY ETRABY, SATLYK GURBANDURDY YOLUNYN 57 KM. YERLESYAN CALYK ENERJI UYJ`. 37 mapping and fill tests passed.
- **Root cause**: Field 35 used Address 1 and Address 2 only when `RequireAddress1` was on. The catalog street omits region and city. The work-permit form printed Address 1 only.
- **Fix**: Both forms print field 35 as the full Address 2 text, then Address 1, including region and city, joined with `, `. Address 2 stays optional. This runs whenever those Linked Records lines have text, including profiles with `RequireAddress1` off.
- **Prevent**: Do not strip region or city from field 35 because fields 33 and 34 already show them. Do not drop Address 2 on the work-permit form.
- **Cross-skill**: pdf-form-mapping

### 2026-12-29 — Pack item 18 family members left to right (mapping)

- **Symptom**: Family members under item 18 Maşgala ýagdaýy printed one member per line, top to bottom. The ministry sample form packs members across the first line, then the next line when that line is full.
- **Try**: XFA dump of the sample stored four members on `_181` only (171 characters). `_181`–`_183` are each 182.875 mm, Times New Roman 8 pt bold. Current split used `ceil(count / 3)`, so three members became three lines.
- **Test**: `VisaFamilyMemberLinesHelperTests.SplitVisaPdfMaritalFamilyLines_keepsThreeMembersOnTheFirstLineWhenTheyFit`, `SplitVisaPdfMaritalFamilyLines_startsTheNextLineWhenTheCurrentLineIsFull`, `PdfMappingHelperTests.MapApplicationData_PacksFamilyMembersLeftToRightOnItem18`, and `PdfWorkPermitFormFieldDisplayTests.FillForm_PacksFamilyMembersLeftToRightOnItem18`. Both templates filled `_181` with the three Bhimrao members on one line and left `_182` and `_183` empty. Underage parent tests still passed. 38 mapping and fill tests passed.
- **Root cause**: `SplitVisaPdfMaritalFamilyLines` divided members evenly across the three item 18 fields.
- **Fix**: Pack members onto `_181`, then `_182`, then `_183`. Keep the current member text. Start the next line when the printed folded length would exceed 171 characters. Members left after line 3 stay on line 3. Underage parent overwrite of `_181` is unchanged.
- **Prevent**: Item 18 family lines fill left to right by printed length. Do not split members evenly across the three fields. GDI `MeasureString` overestimates XFA width; use the sample line capacity.
- **Cross-skill**: pdf-form-mapping

### 2026-12-21 — Fields 31 and 37 from Linked Records locations (mapping)

- **Symptom**: Application form field 31 Barjak serhet ýakalary and field 37 Hereket çägi stayed empty. Linked Records already stored Requested border zone location and Requested work permit location.
- **Try**: XFA dump of both templates showed `_31` tooltip `Barjak serhet ýakalary` and `_38` tooltip `Hereket çägi`. `_37` is the inviting visa line, printed as field 38.
- **Test**: `PdfMappingHelperTests.MapApplicationData_PrintsLinkedRecordsRequestedLocations`, `MapApplicationData_LeavesRequestedLocationFieldsEmptyWhenLinkedRecordsAreBlank`, `PdfWorkPermitFormFieldDisplayTests.FillForm_PrintsLinkedRecordsRequestedLocations`, and `RequestedBorderZoneMergeLineTests`. Both templates filled `_31` as `GARABOGAZ SAHERI` and `_38` as `MARY SAHERI`. Empty or `Ýok` left those keys empty. 28 mapping and fill tests passed.
- **Root cause**: Fill did not write the person Linked Records requested locations onto the application form.
- **Fix**: PDF hydration copies the person requested border-zone and work-permit locations. Both forms print field 31 from the border-zone value and field 37 from the work-permit value, with the single-letter uppercase fold.
- **Prevent**: Trust the XFA tooltip. Printed field 37 is XFA `_38`, not `_37`. Read Linked Records requested locations, not Case summary or the issued work-permit item.
- **Cross-skill**: pdf-form-mapping

### 2026-12-21 — Work-permit field 23 keeps Turkmen letters again (mapping)

- **Symptom**: Application form (work permit) field 23 Wezipesi printed single-letter ASCII (ABATLAYYS) after the fold on every field.
- **Fix**: On the work-permit form only, _23 is uppercased with Turkmen letters kept (ABATLAÝYŞ IŞLERI BOÝUNÇA GÖZEGÇI). Every other field keeps the single-letter fold.
- **Test**: PdfMappingHelperTests.MapApplicationData_WorkPermitForm_KeepsPositionTextAndFoldsStayAddress and PdfWorkPermitFormFieldDisplayTests.FillForm_WorkPermit_KeepsPositionTextAndFoldsStayAddress.
- **Prevent**: A global fold must exclude work-permit _23. This supersedes the line "That includes work-permit field 23" in the entry below.
- **Cross-skill**: pdf-form-mapping
### 2026-12-21 — Single-letter fold on both application forms (mapping)

- **Symptom**: Both application forms printed extra letters for Turkmen and Turkish characters, for example `ş` as `SH` and `ç` as `CH`, on text fields such as 15, 21, and 22.
- **Try**: `NormalizePdfText` expanded those letters into digraphs, then uppercased. Work-permit field 23 kept the stored Turkmen letters.
- **Test**: `PdfMappingHelperTests` and `PdfWorkPermitFormFieldDisplayTests`. Standard stay address `Aşgabat şäheri, 10 ýyl köçesi` filled as `ASGABAT SAHERI, 10 YYL KOCESI`. Married-woman surname at birth `Garaşşyýewa` filled `_02` as `GARASSYYEWA`. Work-permit `_23` filled as `TURBINA (LM6000) TEHNIKI HYZMAT WE ABATLAYYS ISLERI BOYUNCA GOZEGCI`. Work-permit `_35` filled `Çalyk` as `CALYK`. 34 mapping and fill tests passed.
- **Root cause**: The default fill path used digraph expansion for most text fields.
- **Fix**: Every application-form text field now folds each special letter to one uppercase Latin letter (`ç`→`C`, `ş`→`S`, `ý`→`Y`, `ň`→`N`, `ž`→`Z`). That includes work-permit field 23.
- **Prevent**: Keep one Latin letter per special character on both forms. Do not expand `ş` to `SH` or `ç` to `CH`.
- **Cross-skill**: pdf-form-mapping

### 2026-12-21 — Comma and space between parents and stay address on item 49 (mapping)

- **Symptom**: Item 49 printed the parent line and the item 35 address with only a space between them, so the address ran straight on from the parent text.
- **Try**: Officer asked for a space between the parent information and the address, and a comma separating them.
- **Test**: `PersonUnderageParentsTests.FormatDetail_SeparatesParentsAndAddressWithCommaAndSpace` and `PdfMappingHelperTests.MapApplicationData_StandardForm_PrintsUnderageParentsAndStayAddress`. Item 49 printed `KAKASY SONER TEMURHAN 28.05.1989, EJESI DILEK TEMURHAN 18.10.1989, TUR., ` plus the `_35` address. Item 18 stayed the parent line only.
- **Root cause**: `FormatDetail` joined the two parts with a single space.
- **Fix**: Item 49 now prints parent information, then `, `, then the stay address.
- **Prevent**: Keep the comma-and-space separator on item 49. Item 18 stays the parent line without the address.
- **Cross-skill**: pdf-form-mapping

### 2026-12-21 — Restore one parent-information property for both parents (mapping)

- **Symptom**: Father and mother were stored in two Person properties and printed on two item 18 lines.
- **Try**: Officer confirmed the earlier single property for both parents was correct. The sample form prints both parents on the first line under item 18 and on item 49.
- **Test**: `PersonUnderageParentsTests` and `PdfMappingHelperTests.MapApplicationData_StandardForm_PrintsUnderageParentsAndStayAddress`. Standard form printed `KAKASY SONER TEMURHAN 28.05.1989, EJESI DILEK TEMURHAN 18.10.1989, TUR.` on `_181` and the same line plus the `_35` address on `_49`. Work-permit fill left those keys empty. Person Intake for an underage family member lists `UnderageParentInformation` only.
- **Root cause**: The two-property change did not match the sample form, which keeps both parents on one line.
- **Fix**: Restored optional `Person.UnderageParentInformation`. Shown only for a family member under 18. Fill prints that one line under item 18 and on item 49, with the item 35 address after it.
- **Prevent**: Keep both parents in one intake property. Print that stored line as written.
- **Cross-skill**: pdf-form-mapping

### 2026-12-21 — Separate father and mother properties for an underage family member (mapping)

- **Symptom**: Person Intake stored father and mother in one `UnderageParentInformation` field. The standard form prints those details on separate lines under item 18.
- **Try**: XFA dump showed `_181` and `_182` are the first two Maşgala ýagdaýy lines, and `_49` is the single underage parent line.
- **Test**: `PersonUnderageParentsTests` and `PdfMappingHelperTests.MapApplicationData_StandardForm_PrintsUnderageParentsAndStayAddress`. Standard form printed father on `_181`, mother on `_182`, and both parents plus the `_35` address on `_49`. Work-permit fill left those keys empty. Person Intake for an underage family member lists `FatherInformation` and `MotherInformation`.
- **Root cause**: One stored parent line cannot feed the two item 18 fields separately.
- **Fix**: Optional `Person.FatherInformation` and `Person.MotherInformation`. Shown only for a family member under 18. Fill writes father to `_181`, mother to `_182`, and both plus the item 35 address to `_49`.
- **Prevent**: Keep father and mother as two Person properties. Item 18 has separate lines; item 49 is one field and still concatenates both parents with the stay address.
- **Cross-skill**: pdf-form-mapping

### 2026-12-21 — One parent-information field for an underage family member (mapping)

- **Symptom**: Person Intake showed separate father and mother surname, first name, birth date, and citizenship fields for an underage family member.
- **Try**: Officer asked for one property that holds the parent line.
- **Test**: `PersonUnderageParentsTests` and `PdfMappingHelperTests.MapApplicationData_StandardForm_PrintsUnderageParentsAndStayAddress`. Standard form still printed `KAKASY SONER TEMURHAN 28.05.1989, EJESI DILEK TEMURHAN 18.10.1989, TUR.` on `_181` and the same line plus the `_35` address on `_49`. Work-permit fill left those keys empty. Person Intake for an underage family member lists `UnderageParentInformation` only.
- **Root cause**: The first underage-parent design stored eight structured parent fields. The printed form needs one free-text line.
- **Fix**: Optional `Person.UnderageParentInformation` (max 500). Shown only for a family member under 18. Fill prints that text under item 18 and on item 49, with the item 35 address after it.
- **Prevent**: Keep parent details as one intake property. Do not split father and mother into separate Person columns.
- **Cross-skill**: pdf-form-mapping

### 2026-12-21 — Underage family member parents on standard form (mapping)

- **Symptom**: An underage family member form left the line under item 18 and item 49 empty. Person Intake had no father or mother fields.
- **Try**: XFA dump showed `_181` is the line under Maşgala ýagdaýy, `_49` is `Kämillik ýaşyna ýetmedikler...`, and `_35` is `Boljak salgysy`.
- **Test**: `PersonUnderageParentsTests` and `PdfMappingHelperTests.MapApplicationData_StandardForm_PrintsUnderageParentsAndStayAddress`. Standard form printed `KAKASY SONER TEMURHAN 28.05.1989, EJESI DILEK TEMURHAN 18.10.1989, TUR.` on `_181` and the same line plus the `_35` address on `_49`. Work-permit fill left those keys empty.
- **Root cause**: No parent columns on `Person`, and fill did not write the underage parent line.
- **Fix**: Optional father and mother surname, first name, birth date, and citizenship. Shown only for a family member under 18. Standard form writes that line under item 18 and on item 49, with the item 35 address after it.
- **Prevent**: Use the printed item numbers from the form tooltip. `_49` is the underage parent line, not an accompanying passport number.
- **Cross-skill**: pdf-form-mapping

### 2026-12-21 — Application form field 2 surname at birth (mapping)

- **Symptom**: Application form field 2, Doglan wagtyndaky familiýasy, stayed empty. Person Intake had no property for it. The old field reference called `_02` a patronymic.
- **Try**: Spire dump of `Visa_Application_TM_QR_08.pdf` showed `_02` tooltip `Doglan wagtyndaky familiýasy (ozalky familiýa(lary) sy)`. `_01` is Familiýasy and `_03` is Ady.
- **Test**: `PersonPreviousSurnameTests` and `PdfMappingHelperTests.MapApplicationData_FillsSurnameAtBirth_ForAMarriedWoman` / `MapApplicationData_OmitsSurnameAtBirth_ForAMarriedMan`. Married woman `Garaşşyýewa` filled `_02` as `GARASHSHYYEWA`. A married man with a stored value left `_02` empty.
- **Root cause**: No `Person.PreviousSurname` column, and fill-time seed mappings skipped `_02`. Stored gender and marital keys are lowercase (`female`, `married`, `divorced`).
- **Fix**: Optional `Person.PreviousSurname`. Shown on Person Intake and the Person form only for a woman whose marital status is Married or Divorced. Family-member intake also shows marital status so that condition can be set. Fill writes `_02` only when that person qualifies.
- **Prevent**: Match gender and marital status through the resolved lookup key, case-insensitive. Do not treat `_02` as patronymic.
- **Cross-skill**: pdf-form-mapping

### 2026-12-19 — Standard form field 23 single-letter uppercase (mapping)

- **Symptom**: Standard Application form field 23 Wezipesi wrote digraphs, for example `ş` → `SH` and `ç` → `CH`.
- **Try**: `NormalizePdfText` still ran on `_23` when the form variant was Standard.
- **Test**: `PdfMappingHelperTests.MapApplicationData_StandardForm_UppercasesPositionWithSingleLetters` and `PdfWorkPermitFormFieldDisplayTests.FillForm_Standard_FoldsPositionToSingleLetters`. Filled `_23` was `ABATLAYYS ISLERI BOYUNCA GOZEGCI`.
- **Root cause**: The standard form used the digraph normalizer for the position field.
- **Fix**: Standard form field 23 uses the same single-letter uppercase fold as work-permit field 35. Other standard-form text fields keep the digraph normalizer. Work-permit field 23 still keeps Turkmen letters.
- **Prevent**: Apply the single-letter fold only to the field the officer named. Do not change the rest of the standard form unless asked.
- **Cross-skill**: document-copies

### 2026-12-19 — Work-permit field 23 uppercase and stay fields from Linked Record Address 1 (mapping)

- **Symptom**: Application form (work permit) field 23 needed uppercase Turkmen letters. Fields 33, 34, and 35 stayed empty even though Linked Record showed Address 1 for each person.
- **Try**: PDF hydration copied only the case Address 1 note. Linked Record also falls back to the linked residence line (region + city + street). Case `10/-2032` had no note and an empty case default, so stay fields had no text.
- **Test**: `PdfMappingHelperTests.MapApplicationData_WorkPermitForm_KeepsPositionTextAndFoldsStayAddress`, `MapApplicationData_WorkPermitForm_StayFieldsFromPersonAddress1Only`, and `PdfWorkPermitFormFieldDisplayTests.FillForm_WorkPermit_KeepsPositionTextAndFoldsStayAddress`. Filled datasets: `_23` uppercase with `ÝŞÇ`, `_33` `BN`, `_34` `BN15`, `_35` the folded Address 1 line.
- **Root cause**: Stay fields read the note and case default only. Field 23 kept the stored mixed case after the earlier work-permit change.
- **Fix**: Hydrate Address 1 with the same Linked Record resolver. On the work-permit form, 33 and 34 come from that person's Address 1, 35 is that Address 1 only, and 23 is uppercase with Turkmen letters kept.
- **Prevent**: PDF Address 1 must use the same Linked Record text the officer sees. Do not require a separate address note when the linked residence already supplies the line.
- **Cross-skill**: document-copies

### 2026-12-19 — Work-permit field 23 original position and field 35 single-letter fold (mapping)

- **Symptom**: Application form (work permit) field 23 Wezipesi showed the position as uppercase ASCII digraphs, for example `TURBINA(LM6000)TEHNIKI HYZMAT WE ABATLAYYSH ISHLERI BOYUNCHA GOZEGCHI`. Field 35 Boljak salgysy used the same digraphs (`ş` → `SH`, `ç` → `CH`).
- **Try**: `NormalizePdfText` ran on every mapped string, including `_23` and the stay-address overwrite of `_35`.
- **Test**: `PdfMappingHelperTests.MapApplicationData_WorkPermitForm_KeepsPositionTextAndFoldsStayAddress`, `MapApplicationData_StandardForm_UppercasesPositionWithDigraphs`, and `PdfWorkPermitFormFieldDisplayTests.FillForm_WorkPermit_KeepsPositionTextAndFoldsStayAddress`. Filled work-permit XFA datasets kept `_23` as stored and `_35` as `ASGABAT SAHERI, 10 YYL KOCESI`.
- **Root cause**: One normalizer uppercased and expanded Turkmen/Turkish letters for every application-form field.
- **Fix**: `ApplicationFilledFormPdfGenerator` passes `ApplicationFormVariant`. On the work-permit form, `_23` keeps the stored position text, and `_35` folds each special letter to one uppercase Latin letter (`ç`→`C`, `ş`→`S`, `ý`→`Y`, `ň`→`N`, `ž`→`Z`). The standard form still uses the digraph uppercase path.
- **Prevent**: Pass the form variant into `MapApplicationData` for work-permit fill. Field 35 is overwritten in `SetInvitationStayField`, so the fold must run there as well as in the mapping loop.
- **Cross-skill**: document-copies

### 2026-11-28 — Fields 33–35 from Address 1 free text (mapping)

- **Symptom**: PDF 33 Welaýaty and 34 Şäheri stayed empty. They were filled from Region and City business objects. Address 1 is now one free-text line that already contains the region and city.
- **Try**: Preview the application form for a case whose Address 1 names a welaýat and etrap.
- **Test**: `PdfMappingHelperTests.MapApplicationData_UsesAddress1WhenRequireAddress1` and `MapApplicationData_Address2Optional_Field35IsAddress1Only`.
- **Root cause**: Stay fields copied `AddressOfResidence.Region` / `City` codes, or wrote only Address 1 into field 35.
- **Fix**: Infer 33 and 34 choice codes from Address 1 text (catalog names, including `welaýatynyň`). Field 35 is Address 2, then Address 1. Address 2 is optional, so an empty Address 2 leaves field 35 as Address 1 only.
- **Prevent**: Do not read the case Region or City business object to fill 33 or 34.
- **Cross-skill**: —

### 2026-10-07 — Family citizenship on every Maşgala line (mapping)

- **Symptom**: Application form item 18 showed citizenship only after the last family member.
- **Try**: `BuildVisaPdfMaritalFamilySegments` passed `includeCountry` only when `i == rows.Count - 1`.
- **Test**: `VisaFamilyMemberLinesHelperTests.FormatForVisaPdfMaritalFamilyBlock_includesCitizenshipOnEveryMember`.
- **Root cause**: The visa PDF marital block attached `CountryCode` to the final segment only.
- **Fix**: Each family segment includes that member's citizenship code.
- **Prevent**: Do not gate `includeCountry` on the last row.
- **Cross-skill**: —

### 2026-10-05 — Field 30 last issued visa (mapping)

- **Symptom**: Application form section 30 (Soňky berlen wiza) was empty. Çakylyk Almak did not link a previous visa.
- **Try**: Field `_30` had no seed mapping.
- **Test**: `PdfMappingHelperTests.LastIssuedVisaSummary_JoinsDegreeTypeNumberAndValidity` and seed path `_30` → `Pdf_LastIssuedVisaSummary`. Full solution test was not re-run.
- **Root cause**: No mapping, and the invitation profile did not pin the latest visa.
- **Fix**: Map `_30` to degree, entry type, number, and start–end from the linked visa. Expired visas are included for Çakylyk Almak.
- **Prevent**: Section 30 is the linked last visa, not the visa type being requested on the case summary.
- **Cross-skill**: visa2026-application-profile

### 2026-10-05 — Fields 6 and 7 citizenship vs birth country swapped (mapping)

- **Symptom**: Application form **6. Raýatlygy** showed `Person.CountryOfBirth` (for example BGR). That value belongs on **7. Doglan ýurdy**.
- **Try**: Seed mapped `_06` → `CountryOfBirth` and `_07` → `Nationality`, matching an old field-reference note. The XFA template tooltips are the opposite: `_06` is Raýatlygy, `_07` is Doglan ýurdy.
- **Test**: `PdfMappingHelperTests.FinalizeMappings_AssignsCitizenshipAndBirthCountryToPrintedLabels`. Full solution test was not re-run.
- **Root cause**: Printed labels and XFA names were swapped in the mapping notes. `_06` is citizenship; `_07` is country of birth.
- **Fix**: `_06` → `Person.Nationality.Code`; `_07` → `Person.CountryOfBirth.Code`.
- **Prevent**: Trust the template tooltip/caption on `_06` and `_07`, not the old “14/15” labels in the field reference.
- **Cross-skill**: —

### 2026-10-05 — Field 25 visa degree shows TR2 for BS1 (filler)

- **Symptom**: Case summary Visa type **BS1 — Entrepreneurship**; application form field **25. Wizanyň derejesi** showed **TR2 - USTASYR**.
- **Try**: Catalog `PdfForm_Code` for BS1 is 14, and the filler already wrote 14. The XFA choice list also stores 14 on TR2.
- **Test**: Loaded `Visa_Application_TM_QR_08.pdf`, unbound TR2 from 14, saved, reloaded. Save code for BS1 stayed 14; TR2 no longer used 14; datasets `_25` stayed `14`. Full `dotnet test` was stopped because the solution compile did not finish.
- **Root cause**: Template field `_25` uses save value `14` for both **BS1 - ISEWURLIK** and **TR2 - USTASYR**. The viewer binds 14 to the later row.
- **Fix**: On fill, keep 14 only on the case `VisaType.LocalizationKey` (`PdfVisaDegreeChoiceList`).
- **Prevent**: Do not give BS1 and TR2 different catalog codes; the ministry raw value for this slot is still 14. Disambiguate the choice list in the filled PDF.
- **Cross-skill**: —

### 2026-08-17 — Foxit paints ImageField1; pdf.js preview does not (filler)

- **Symptom**: Officers saw the photo in Foxit after Download, but browser Application form Preview left FOTO empty.
- **Try**: Earlier stream dump missed object-stream XFA packets and concluded SaveToFile dropped the image. Foxit screenshots disprove that for the Download file. pdf.js `enableXfa` still leaves ImageField1 blank (`href` / `$content` empty).
- **Test**: Download → Foxit shows FOTO. Preview uses Person.Photo overlay at template coordinates (document-copies `?v=xfaphoto2`).
- **Root cause**: pdf.js XFA image widgets do not resolve the saved ImageField1 packet the way Adobe/Foxit do.
- **Fix**: Keep Spire image XML patch for Foxit. Do not flatten XFA for Chrome. Preview overlay is required.
- **Prevent**: Do not iframe XFA or Spire-flatten for photo preview. Do not treat a naive PDF stream scan as proof the image is absent.
- **Cross-skill**: document-copies

### 2026-08-17 — Spire SaveToFile drops XFA ImageField1 (filler)

- **Symptom**: Application form Preview FOTO box empty even when Person.Photo exists and text fields fill.
- **Try**: ImageField1 is XfaImageField; ImageValueBase64 + XmlDatasets + XmlTemplate `<image>` all set in memory. Saved PDF still has empty `<ImageField1/>` and no XFAImages.
- **Test**: `FillForm_AssignsImageField1InMemory` (logs). Preview overlay covered in document-copies.
- **Root cause**: Spire 12.x SaveToFile does not persist XFA image XML mutations.
- **Fix**: Keep the in-memory XML patch; browser preview overlays Person.Photo (`PdfPersonPhotoDataUri`). Foxit Download still depends on ÇAP ET / Adobe image handling, not pdf.js.
- **Prevent**: Do not treat datasets InnerText as saved just because the log line ran.
- **Cross-skill**: document-copies

### 2026-08-17 — Application form Preview filled family only (mapping | filler)

- **Symptom**: After the Application.* rewrite, Preview still downloaded an empty Şahsy kagyzy. Item 18 family text appeared; name/passport/company widgets stayed blank. Footer said the form was downloaded.
- **Try**: Family `_181`–`_183` are injected in `NormalizeFamilyMemberMappings` even when `PdfFormMapping` rows are missing. Person/passport keys are not. Spire `field.Name` is often `_03` / `_03[0]`, while mappings use the full `topmostSubform[0].Page1[0]._03[0]` path, so exact `TryGetValue` misses.
- **Test**: `FinalizeMappings_AddsPersonAndPassportWhenDatabaseEmpty`, `TryGetValue_MatchesFullPathToShortXfaName`. Stop F5, rebuild, F5. On **8/-009** Document copies → Application form Preview — Familyasy/Ady and passport number should fill.
- **Root cause**: Fill used DB mappings only (plus family normalize) and required an exact XFA name match.
- **Fix**: `PdfFormMappingSeedCatalog` + `FinalizeMappings` always ensure core person/passport/company keys. `PdfXfaFieldValueLookup` matches last node name (`_03` ↔ `..._03[0]`).
- **Prevent**: Do not rely on PdfFormMapping rows being present for core visa fields. Do not match `data[field.Name]` only.
- **Cross-skill**: document-copies | visa2026-application-profile

### 2026-08-17 — Application.* PDF paths miss ApplicationProfileInstance (mapping)

- **Symptom**: Document copies application form downloaded with name/passport/company empty. A few dropdowns showed template defaults (ÇAKYLÝYK / ADATY). Family lines (Pdf_FamilyMembers*) still filled.
- **Try**: Workspace form uses `ApplicationRosterMergeLine` hydrated from People + ResolvedLinks. PdfFormMapping still uses `Application.ApplicationType.*` / `Application.Application_Company_*` from the ApplicationItem era. Merge line navigation is `ApplicationProfileInstance`.
- **Test**: `PdfMappingHelperTests` (person name, `Application.*` rewrite, linked passport). Stop F5, rebuild, F5. On **8/-009** Document copies → Application form Preview — surname/name and passport number should fill.
- **Root cause**: `GetValueByPath` / expressions resolved `Application` on the merge line (missing) so application-level fields were skipped. Person/passport paths were valid once the line had Person + CurrentPassport; rewrite also walks proxy types for nested properties.
- **Fix**: Rewrite `Application.` → `ApplicationProfileInstance.` when reading values (not in the visibility gate). Alias `Application` on the merge line. Hydrate with `SuppressPersonCurrentFieldSync`.
- **Prevent**: Do not map PDF fields from a property named `Application` on the roster line. New mappings may use `ApplicationProfileInstance.*` or `Person.*` / `CurrentPassport.*`.
- **Cross-skill**: document-copies | visa2026-application-profile

### 2026-06-05 — Family members mapped to item 18, not _241 (mapping)

- **Symptom**: Visa PDF showed `ESRA AKSOY; 12.10.1989; AYALY` under item 24 (work experience); item 18 family lines empty.
- **Try**: Dump XFA keys near `_18` / `_24`; compare with officer reference PDF.
- **Test**: Document copies application form download — family text under item 18 (`_181`–`_183`), item 24 blank.
- **Root cause**: `PdfFormMapping` pointed `Pdf_FamilyMembersAggregateText` at `_241[0]` (work/profession text near item 24) and used semicolon aggregate format.
- **Fix**: Map `Pdf_FamilyMembersMaritalLine1/2/3` → `_181`–`_183`; delete `_241` mapping via `FamilyMembersPdfFormMappingUpdater`; format `REL NAME DATE` with country on last segment (`VisaFamilyMemberLinesHelper.FormatForVisaPdfMaritalFamilyBlock`).
- **Prevent**: Pdf field reference documents `_241` as work text only; seed + migration updater for existing DBs.
- **Cross-skill**: —

### 2026-06-05 — Stale `_241` DB row bypassed item-18 fix (mapping)

- **Symptom**: After code fix, format correct (`AYALY ESRA AKSOY…`) but still under item 24 / `_241`; item 18 lines empty.
- **Try**: Inspect XFA template — `_181`–`_183` tooltips = Maşgala ýagdaýy; `_241` tooltip = Wezipe boýunça iş tejribesi.
- **Test**: Rebuild + regenerate PDF without DB migration — still wrong until mapping load normalized.
- **Root cause**: `CreateMappingIfNotExists` left legacy `_241` → `Pdf_FamilyMembersAggregateText` in DB; `FamilyMembersPdfFormMappingUpdater` had not run (no module version bump / restart).
- **Fix**: `PdfMappingHelper.GetMappings` normalizes mappings at fill time (drop `_241` family row, force `_181`–`_183` line paths); `PdfFormMappingUpdater` + `FamilyMembersPdfFormMappingUpdater` persist same correction.
- **Prevent**: Do not rely on seed-only for mapping corrections — always migrate existing rows or normalize at load.
- **Cross-skill**: lifecycle-docker (FORCE_XAF_DB_UPDATE if admin rows still stale in UI)

### 2026-06-05 — Item 21 Okan ýeri empty (expression mapping)

- **Symptom**: Field 19–20 (Bilimi, Hünäri) filled; item 21 Okan ýeri blank on generated PDF.
- **Try**: Compare DB `PdfFormMapping` for `_21` — legacy `Expression` with `Concat(CurrentEducation.EducationCountry.Name, …)`.
- **Test**: Employee with `CurrentEducation` set → item 21 shows `TUR, INSTITUTION NAME` (uppercased by PDF normalizer).
- **Root cause**: Criteria `Concat` on nested navigations unreliable; used `Name` instead of country `Code`.
- **Fix**: `ApplicationItem.Pdf_EducationPlaceOfStudy` (`{Code}, {Institution NameTm-first}`); map `_21` as Property; runtime + `EducationPlacePdfFormMappingUpdater` rewrite legacy rows.
- **Prevent**: Prefer computed `Pdf_*` properties over expressions for multi-hop BO paths; match `Education_CountryCode` / `Education_InstitutionName` report pattern.
- **Cross-skill**: —

### 2026-06-06 — Classify mapping vs document copies bugs

- **Symptom**: Officer reports “Document copies application form wrong.”
- **Try**: Confirm download succeeds; open PDF and inspect **which fields** are empty vs wrong value.
- **Test**: Fix mapping → Document copies row works without dialog code changes.
- **Root cause**: Same generator (`ApplicationFilledFormPdfGenerator`) used by dialog and batch worker; UI skill is wrong owner for field content.
- **Fix**: Route to **pdf-form-mapping**; check `PdfFormMapping`, logs, `PdfMappingSourceGate`.
- **Prevent**: Scenarios tables in both skills cross-link; do not change Blazor for mapping-only issues.
- **Cross-skill**: document-copies

### 2026-06-06 — PdfMappingSourceGate skips hidden slots

- **Symptom**: PDF field empty though related BO has data; application type hides document slot in UI.
- **Try**: Compare `ApplicationType` Show* flags with mapping `PropertyPath` / expression references.
- **Test**: After enabling slot or setting link, field fills; gate skip logged at Debug.
- **Root cause**: Intentional — PDF should not show out-of-scope slots (matches XAF Appearance).
- **Fix**: Admin expectation: add mapping only for in-scope paths; or officer must set ApplicationItem link.
- **Prevent**: Document in `PdfFormMapping.md` §3.1; triage table in SKILL.md.
- **Cross-skill**: lookup-data (ApplicationType flags)

### 2026-06-06 — XFA merge: do not use MergeFiles

- **Symptom**: Merged PDF shows XFA “Please wait…” placeholder; filled data lost.
- **Try**: Search for `MergeFiles` or indiscriminate Spire merge on filled streams.
- **Test**: Page-by-page import per `XFA_PDF_Integration.md`.
- **Root cause**: `MergeFiles` reconstructs XFA layer from streams.
- **Fix**: Use page import loop documented in XFA integration guide.
- **Prevent**: Any new merge code for filled forms must follow XFA doc — not scan merger (PdfSharpCore) patterns.
- **Cross-skill**: —
