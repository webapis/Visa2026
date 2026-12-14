# Application Profile — case / wizard field visibility

**Purpose:** Officer-facing snapshot of which **Results & fields** (`Require*`) flags are on for each Calik Energi profile. Those flags drive the profile wizard **Netijeler we meýdanlar** step and the instance **Case summary** / create Case summary Use fields.
**Source of truth (seed):** `Visa2026.Module/DatabaseUpdate/LookupCatalogs/tenant/application-profile.calik-energi.json`.
**Runtime:** `ApplicationWorkspaceCaseHeaderFieldsHelper` (case/create) · profile wizard Results step · `ApplicationProfileConfigurationResolver`.
**Related:** [`APPLICATION_PROFILE_PLAN.md`](APPLICATION_PROFILE_PLAN.md) · [`APPLICATION_PROFILE_PROGRESS_STEPS.md`](APPLICATION_PROFILE_PROGRESS_STEPS.md) · skill visa2026-application-profile.

**Snapshot:** 35 profiles. Re-generate from the JSON after `Require*` edits. Legend: **✓** = require/visible on, **—** = off.

To change visibility for a profile, say the **Code** and the field abbr (or label) to turn **on** or **off**.

---

## Case / wizard field columns

| Abbr | JSON key | Field (EN) |
|------|----------|------------|
| **VT** | `RequireVisaType` | Visa type |
| **VC** | `RequireVisaCategory` | Visa category |
| **VP** | `RequireVisaPeriod` | Visa period |
| **BZ** | `RequireBorderZone` | Border zone |
| **MS** | `RequireMigrationService` | Migration service |
| **SD** | `RequireStartDate` | Start date |
| **ED** | `RequireEndDate` | End date |
| **FR** | `RequireFromRegion` | From region |
| **FC** | `RequireFromCity` | From city |
| **TR** | `RequireToRegion` | To region |
| **TC** | `RequireToCity` | To city |
| **BT** | `RequireBusinessTripAddress` | Business trip address |
| **A1** | `RequireAddress1` | Address 1 |
| **A2** | `RequireAddress2` | Address 2 |
| **Pu** | `RequirePurpose` | Purpose |
| **Pr** | `RequireProject` | Project |
| **De** | `RequireDepartment` | Department |
| **Ur** | `RequireUrgency` | Urgency |
| **PN** | `RequireProcessNumber` | Process number |
| **WL** | `RequireWorkPermitLocation` | Work permit location |
| **En** | `RequireEntryDate` | Entry date |
| **CP** | `RequireEntryCheckPoint` | Entry check point |
| **Tg** | `RequireTargetApplicationProfileInstance` | Target application |
| **Org** | `RequireSubmitToOrganization` | Submit to organization |

---

## Full matrix — case / wizard Use fields

| Code | Name | Family | VT | VC | VP | BZ | MS | SD | ED | FR | FC | TR | TC | BT | A1 | A2 | Pu | Pr | De | Ur | PN | WL | En | CP | Tg | Org |
|------|------|--------| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | |
| business_trip_arrival | Iş Saparyna Gelmek | BusinessTrip | — | — | — | — | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — | — | — | — | — | — |
| business_trip_departure | Iş Saparyna Gitmek | BusinessTrip | — | — | — | — | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — | — | — | — | — | — |
| cancel_application | Ýüztutmany Ýatyrmak | Cancellation | — | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — |
| cancel_borderzone | Serhet Ýaka Rugsady Ýatyrmak | Cancellation | — | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — |
| cancel_invitation | Çakylygy Ýatyrmak | Cancellation | — | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — |
| cancel_invitation_wp | Çakylyk we Iş Rugsatnamasyny Ýatyrmak | Cancellation | — | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — |
| cancel_visa | Wizany Ýatyrmak | Cancellation | — | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — |
| cancel_visa_wp | Wiza we Iş Rugsatnamany Ýatyrmak | Cancellation | — | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — |
| cancel_workpermit | Iş Rugsatnamany Ýatyrmak | Cancellation | — | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — |
| seretmezlik | Seretmezlik | Cancellation | — | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | ✓ | ✓ | — | — | — | — | — | ✓ | ✓ |
| change_invitation | Çakylygy üýtgetmek | Change | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | — | — | — |
| pasport_change | Wizany KP>Täze Pasporta Geçirmek | Change | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | ✓ | — | — | — | — |
| visa_category_change | Wiza Kategoriýasyny üýtgetmek | Change | — | ✓ | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | — | ✓ | — | — | — | — |
| change_workpermit | Iş Rugsatnama goşmaça  barjak ýeri | Issuance | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | ✓ | ✓ | — | — | ✓ | — | — | — | — |
| extend_visa_wp | Wiza we Iş Rugsatnamasyny Uzaltmak | Issuance | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | ✓ | ✓ | ✓ | — | — | — | — | — | — |
| get_border_zone | Serhet Ýaka Üçin Rugsatnama Almak | Issuance | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | ✓ | ✓ | — | — | ✓ | — | — | — | — |
| get_invitation | Çakylyk Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | ✓ | ✓ | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| get_invitation_according_to_wp | İş Rugsatnama görä Çakylyk Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | — | — | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| get_invitation_fm | Çakylyk Almak Maşgala agzasy | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | ✓ | — | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| get_invitation_service_passport | Gulluk Pasporty Üçin Çakylyk Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | ✓ | — | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| get_invitation_wp | Çakylyk we Iş Rugsatnamasyny Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | ✓ | — | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| visa_exit | Çykyş  Wiza Resmileşdirmek | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | ✓ | — | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| visa_ext | Wiza Möhletini Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | ✓ | — | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| visa_ext_according_to_wp | Iş Rugsatnamasyna Görä Wizany Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | ✓ | — | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| visa_ext_fm | Wiza Möhletini Uzaltmak Maşgala agzasy | Issuance | ✓ | — | — | ✓ | — | — | — | — | — | — | — | — | ✓ | — | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| visa_for_new_born_fm | Täze dogulan çaga wiza resmileşdirmek Maşgala agzasy | Issuance | ✓ | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — |
| workpermit_extension | Iş Rugsatnamasyny Uzaltmak | Issuance | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | ✓ | ✓ | — | — | ✓ | — | — | — | — |
| check_in_from_abroad | Hasaba Almak (Daşary ýurtdan gelmegi sebäpli) | Registration | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — |
| check_in_internal | Hasaba Almak (Welaýatdan gelmegi sebäpli) | Registration | — | — | — | — | ✓ | — | — | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | — |
| check_out | Hasapdan Çykarmak (Daşary ýurda gitmegi) | Registration | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — |
| check_out_internal | Hasapdan Çykarmak (Başga welaýata gitmegi) | Registration | — | — | — | — | ✓ | — | — | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | — |
| reg_extension | Hasaba alyşy uzaltmak | Registration | — | — | — | — | ✓ | — | — | — | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — |
| reg_info_change_address | Hasaba alyş maglumatyň üýtgemegi (Salgy Çalyşmagy) | Registration | — | — | — | — | ✓ | — | — | — | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — |
| reg_info_change_passport | Hasaba alyş maglumatyň üýtgemegi (Pasport Çalışmagy) | Registration | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — |
| reg_info_change_visa | Hasaba alyş maglumatyň üýtgemegi (Visa Çalyşmagy) | Registration | — | — | — | — | ✓ | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — | — |

---

## Person-related data columns (wizard step Adam maglumatlary)

| Abbr | JSON key | Field (EN) |
|------|----------|------------|
| **PP** | `RequirePersonPassport` | Passport |
| **PE** | `RequirePersonEducation` | Education |
| **PO** | `RequirePersonPosition` | Position |
| **PA** | `RequirePersonAddressOfResidence` | Address of residence |
| **PV** | `RequirePersonVisa` | Visa |
| **PI** | `RequirePersonInvitationItem` | Invitation item |
| **PW** | `RequirePersonWorkPermitItem` | Work permit item |
| **PB** | `RequirePersonBorderZoneItem` | Border zone item |
| **PS** | `RequirePersonSalary` | Salary |
| **PM** | `RequirePersonMedical` | Medical |
| **PR** | `RequirePersonRejectionItem` | Rejection item |
| **PT** | `RequirePersonTravelHistory` | Travel history |

## Full matrix — person toggles

| Code | Name | Family | PP | PE | PO | PA | PV | PI | PW | PB | PS | PM | PR | PT |
|------|------|--------| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | |
| business_trip_arrival | Iş Saparyna Gelmek | BusinessTrip | ✓ | — | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| business_trip_departure | Iş Saparyna Gitmek | BusinessTrip | ✓ | — | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| cancel_application | Ýüztutmany Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | — |
| cancel_borderzone | Serhet Ýaka Rugsady Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | — | — | ✓ | — | — | — | — |
| cancel_invitation | Çakylygy Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | ✓ | — | — | — | — | — | — |
| cancel_invitation_wp | Çakylyk we Iş Rugsatnamasyny Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | ✓ | ✓ | — | — | — | — | — |
| cancel_visa | Wizany Ýatyrmak | Cancellation | ✓ | — | ✓ | — | ✓ | — | — | — | — | — | — | — |
| cancel_visa_wp | Wiza we Iş Rugsatnamany Ýatyrmak | Cancellation | ✓ | — | ✓ | — | ✓ | — | ✓ | — | — | — | — | — |
| cancel_workpermit | Iş Rugsatnamany Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | — | ✓ | — | — | — | — | — |
| seretmezlik | Seretmezlik | Cancellation | ✓ | — | ✓ | — | — | — | — | — | — | — | — | — |
| change_invitation | Çakylygy üýtgetmek | Change | ✓ | ✓ | ✓ | — | — | ✓ | — | — | — | — | — | — |
| pasport_change | Wizany KP>Täze Pasporta Geçirmek | Change | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| visa_category_change | Wiza Kategoriýasyny üýtgetmek | Change | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| change_workpermit | Iş Rugsatnama goşmaça  barjak ýeri | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | ✓ | — | — | — |
| extend_visa_wp | Wiza we Iş Rugsatnamasyny Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | ✓ | — | — | — |
| get_border_zone | Serhet Ýaka Üçin Rugsatnama Almak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | ✓ | — | — | — | — |
| get_invitation | Çakylyk Almak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| get_invitation_according_to_wp | İş Rugsatnama görä Çakylyk Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | ✓ | — | ✓ | ✓ | — | — |
| get_invitation_fm | Çakylyk Almak Maşgala agzasy | Issuance | ✓ | — | ✓ | ✓ | — | — | — | — | — | ✓ | — | — |
| get_invitation_service_passport | Gulluk Pasporty Üçin Çakylyk Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — |
| get_invitation_wp | Çakylyk we Iş Rugsatnamasyny Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | ✓ | — | ✓ | ✓ | — | — |
| visa_exit | Çykyş  Wiza Resmileşdirmek | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | ✓ | — | — |
| visa_ext | Wiza Möhletini Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | ✓ | — | — |
| visa_ext_according_to_wp | Iş Rugsatnamasyna Görä Wizany Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | ✓ | ✓ | — | — |
| visa_ext_fm | Wiza Möhletini Uzaltmak Maşgala agzasy | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| visa_for_new_born_fm | Täze dogulan çaga wiza resmileşdirmek Maşgala agzasy | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — |
| workpermit_extension | Iş Rugsatnamasyny Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | ✓ | ✓ | — | — |
| check_in_from_abroad | Hasaba Almak (Daşary ýurtdan gelmegi sebäpli) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| check_in_internal | Hasaba Almak (Welaýatdan gelmegi sebäpli) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| check_out | Hasapdan Çykarmak (Daşary ýurda gitmegi) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| check_out_internal | Hasapdan Çykarmak (Başga welaýata gitmegi) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| reg_extension | Hasaba alyşy uzaltmak | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| reg_info_change_address | Hasaba alyş maglumatyň üýtgemegi (Salgy Çalyşmagy) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| reg_info_change_passport | Hasaba alyş maglumatyň üýtgemegi (Pasport Çalışmagy) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| reg_info_change_visa | Hasaba alyş maglumatyň üýtgemegi (Visa Çalyşmagy) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |

---

## Notes

- Turning a flag **on** shows the field on create Case summary and on the open-case Case summary (when the runtime gate agrees).
- Turning a flag **off** hides it there; existing saved values on instances are not deleted by a seed change alone.
- Some fields have extra runtime gates (e.g. work-permit location when producing a work permit, process number when producing issued documents). The matrix shows the seed `Require*` only.
- Defaults (`DefaultVisaTypeLocalizationKey`, etc.) are not listed here — only visibility.
- Progress timeline steps stay in [`APPLICATION_PROFILE_PROGRESS_STEPS.md`](APPLICATION_PROFILE_PROGRESS_STEPS.md).
