# Application Profile — Person data configuration

**Purpose:** Officer-facing snapshot of which **Person data** (`RequirePerson*`) flags and Last/Max counts are set for each Calik Energi profile. Those flags drive the profile wizard **Adam maglumatlary** step and Linked Records / people completeness.
**Source of truth (seed):** `Visa2026.Module/DatabaseUpdate/LookupCatalogs/tenant/application-profile.calik-energi.json`.
**Runtime:** profile wizard Person data step · `ApplicationProfilePersonLastCount` · Linked Records completeness.
**Related:** [`APPLICATION_PROFILE_CASE_FIELDS.md`](APPLICATION_PROFILE_CASE_FIELDS.md) (case / Results & fields Use visibility) · [`APPLICATION_PROFILE_PLAN.md`](APPLICATION_PROFILE_PLAN.md) · skill visa2026-application-profile.

**Snapshot:** 35 profiles. Re-generate from the JSON after any `RequirePerson*` / LastCount / MaxCount edit. Legend: **✓** = require/visible on, **—** = off. Count columns show the effective Last/Max value when the matching Require flag is on (JSON omit = catalog default **1**); otherwise **—**.

To change Person data for a profile, say the **Code** and the field abbr (or label) to turn **on** or **off**, and the Last/Max count when needed.

---

## Person data columns (wizard step Adam maglumatlary)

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

### Last / Max count columns

| Abbr | JSON key | Applies when | Notes |
|------|----------|--------------|-------|
| **PPn** | `PersonPassportLastCount` | PP on | Last 1–3 |
| **PVn** | `PersonVisaLastCount` | PV on | Last 1–3 |
| **PIn** | `PersonInvitationItemLastCount` | PI on | Last 1–3 |
| **PWn** | `PersonWorkPermitItemLastCount` | PW on | Last 1–3 |
| **PBn** | `PersonBorderZoneItemLastCount` | PB on | Last 1–3 |
| **PAn** | `PersonAddressOfResidenceMaxCount` | PA on | Max 1–2 (slot 2 optional). Seed today uses **one** address-of-residence flag — not separate Address 1 / Address 2 keys. |

---

## Full matrix — person toggles

| Code | Name | Family | PP | PE | PO | PA | PV | PI | PW | PB | PS | PM | PR | PT |
|------|------|--------| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| business_trip_arrival | Iş Saparyna Gelmek | BusinessTrip | ✓ | — | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| business_trip_departure | Iş Saparyna Gitmek | BusinessTrip | ✓ | — | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| cancel_application | Ýüztutmany Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — | — |
| cancel_borderzone | Serhet Ýaka Rugsady Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | — | — | ✓ | — | — | — | — |
| cancel_invitation | Çakylygy Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | ✓ | — | — | — | — | — | — |
| cancel_invitation_wp | Çakylyk we Iş Rugsatnamasyny Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | ✓ | ✓ | — | — | — | — | — |
| cancel_visa | Wizany Ýatyrmak | Cancellation | ✓ | — | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| cancel_visa_wp | Wiza we Iş Rugsatnamany Ýatyrmak | Cancellation | ✓ | — | ✓ | — | ✓ | — | ✓ | — | — | — | — | — |
| cancel_workpermit | Iş Rugsatnamany Ýatyrmak | Cancellation | ✓ | ✓ | ✓ | — | — | — | ✓ | — | — | — | — | — |
| seretmezlik | Seretmezlik | Cancellation | ✓ | — | ✓ | — | — | — | — | — | — | — | — | — |
| change_invitation | Çakylygy üýtgetmek | Change | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — | — | — |
| pasport_change | Wizany KP>Täze Pasporta Geçirmek | Change | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| visa_category_change | Wiza Kategoriýasyny üýtgetmek | Change | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| change_workpermit | Iş Rugsatnama goşmaça  barjak ýeri | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — | — |
| extend_visa_wp | Wiza we Iş Rugsatnamasyny Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — | — |
| get_border_zone | Serhet Ýaka Üçin Rugsatnama Almak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | ✓ | — | — | — | — |
| get_invitation | Çakylyk Almak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| get_invitation_according_to_wp | İş Rugsatnama görä Çakylyk Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | ✓ | — | — | — | — | — |
| get_invitation_fm | Çakylyk Almak Maşgala agzasy | Issuance | ✓ | — | ✓ | ✓ | — | — | — | — | — | — | — | — |
| get_invitation_service_passport | Gulluk Pasporty Üçin Çakylyk Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — |
| get_invitation_wp | Çakylyk we Iş Rugsatnamasyny Almak | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — |
| visa_exit | Çykyş  Wiza Resmileşdirmek | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| visa_ext | Wiza Möhletini Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| visa_ext_according_to_wp | Iş Rugsatnamasyna Görä Wizany Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — | — |
| visa_ext_fm | Wiza Möhletini Uzaltmak Maşgala agzasy | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — |
| visa_for_new_born_fm | Täze dogulan çaga wiza resmileşdirmek Maşgala agzasy | Issuance | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | — | — |
| workpermit_extension | Iş Rugsatnamasyny Uzaltmak | Issuance | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | — | — | — | — |
| check_in_from_abroad | Hasaba Almak (Daşary ýurtdan gelmegi sebäpli) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| check_in_internal | Hasaba Almak (Welaýatdan gelmegi sebäpli) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| check_out | Hasapdan Çykarmak (Daşary ýurda gitmegi) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| check_out_internal | Hasapdan Çykarmak (Başga welaýata gitmegi) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| reg_extension | Hasaba alyşy uzaltmak | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| reg_info_change_address | Hasaba alyş maglumatyň üýtgemegi (Salgy Çalyşmagy) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| reg_info_change_passport | Hasaba alyş maglumatyň üýtgemegi (Pasport Çalışmagy) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |
| reg_info_change_visa | Hasaba alyş maglumatyň üýtgemegi (Visa Çalyşmagy) | Registration | ✓ | ✓ | ✓ | ✓ | ✓ | — | — | — | — | — | — | ✓ |

## Full matrix — Last / Max counts

| Code | Name | Family | PPn | PAn | PVn | PIn | PWn | PBn |
|------|------|--------| :---: | :---: | :---: | :---: | :---: | :---: |
| business_trip_arrival | Iş Saparyna Gelmek | BusinessTrip | 1 | 1 | 1 | — | — | — |
| business_trip_departure | Iş Saparyna Gitmek | BusinessTrip | 1 | 1 | 1 | — | — | — |
| cancel_application | Ýüztutmany Ýatyrmak | Cancellation | 1 | — | — | — | — | — |
| cancel_borderzone | Serhet Ýaka Rugsady Ýatyrmak | Cancellation | 1 | — | — | — | — | 1 |
| cancel_invitation | Çakylygy Ýatyrmak | Cancellation | 1 | — | — | 2 | — | — |
| cancel_invitation_wp | Çakylyk we Iş Rugsatnamasyny Ýatyrmak | Cancellation | 1 | — | — | 2 | 2 | — |
| cancel_visa | Wizany Ýatyrmak | Cancellation | 1 | 1 | 2 | — | — | — |
| cancel_visa_wp | Wiza we Iş Rugsatnamany Ýatyrmak | Cancellation | 1 | — | 2 | — | 2 | — |
| cancel_workpermit | Iş Rugsatnamany Ýatyrmak | Cancellation | 1 | — | — | — | 2 | — |
| seretmezlik | Seretmezlik | Cancellation | 1 | — | — | — | — | — |
| change_invitation | Çakylygy üýtgetmek | Change | 1 | 2 | — | 1 | — | — |
| pasport_change | Wizany KP>Täze Pasporta Geçirmek | Change | 2 | 1 | 1 | — | — | — |
| visa_category_change | Wiza Kategoriýasyny üýtgetmek | Change | 1 | 1 | 1 | — | — | — |
| change_workpermit | Iş Rugsatnama goşmaça  barjak ýeri | Issuance | 1 | 1 | 1 | — | 1 | — |
| extend_visa_wp | Wiza we Iş Rugsatnamasyny Uzaltmak | Issuance | 1 | 1 | 1 | — | 1 | — |
| get_border_zone | Serhet Ýaka Üçin Rugsatnama Almak | Issuance | 1 | 1 | 1 | — | — | 1 |
| get_invitation | Çakylyk Almak | Issuance | 1 | 2 | 1 | — | — | — |
| get_invitation_according_to_wp | İş Rugsatnama görä Çakylyk Almak | Issuance | 1 | 1 | — | — | 1 | — |
| get_invitation_fm | Çakylyk Almak Maşgala agzasy | Issuance | 1 | 1 | — | — | — | — |
| get_invitation_service_passport | Gulluk Pasporty Üçin Çakylyk Almak | Issuance | 1 | 1 | — | — | — | — |
| get_invitation_wp | Çakylyk we Iş Rugsatnamasyny Almak | Issuance | 1 | 1 | — | — | — | — |
| visa_exit | Çykyş  Wiza Resmileşdirmek | Issuance | 1 | 1 | 1 | — | — | — |
| visa_ext | Wiza Möhletini Uzaltmak | Issuance | 1 | 1 | 1 | — | — | — |
| visa_ext_according_to_wp | Iş Rugsatnamasyna Görä Wizany Uzaltmak | Issuance | 1 | 1 | 1 | — | 1 | — |
| visa_ext_fm | Wiza Möhletini Uzaltmak Maşgala agzasy | Issuance | 1 | 1 | 1 | — | — | — |
| visa_for_new_born_fm | Täze dogulan çaga wiza resmileşdirmek Maşgala agzasy | Issuance | 1 | 1 | — | — | — | — |
| workpermit_extension | Iş Rugsatnamasyny Uzaltmak | Issuance | 1 | 1 | 1 | — | 1 | — |
| check_in_from_abroad | Hasaba Almak (Daşary ýurtdan gelmegi sebäpli) | Registration | 1 | 1 | 1 | — | — | — |
| check_in_internal | Hasaba Almak (Welaýatdan gelmegi sebäpli) | Registration | 1 | 1 | 1 | — | — | — |
| check_out | Hasapdan Çykarmak (Daşary ýurda gitmegi) | Registration | 1 | 1 | 1 | — | — | — |
| check_out_internal | Hasapdan Çykarmak (Başga welaýata gitmegi) | Registration | 1 | 1 | 1 | — | — | — |
| reg_extension | Hasaba alyşy uzaltmak | Registration | 1 | 1 | 1 | — | — | — |
| reg_info_change_address | Hasaba alyş maglumatyň üýtgemegi (Salgy Çalyşmagy) | Registration | 1 | 1 | 1 | — | — | — |
| reg_info_change_passport | Hasaba alyş maglumatyň üýtgemegi (Pasport Çalışmagy) | Registration | 1 | 1 | 1 | — | — | — |
| reg_info_change_visa | Hasaba alyş maglumatyň üýtgemegi (Visa Çalyşmagy) | Registration | 1 | 1 | 1 | — | — | — |

---

## Notes

- Turning a Person data flag **on** shows the row type on the wizard Person data step and Linked Records; missing required rows are flagged for completeness (they do not block create).
- Turning a flag **off** hides it there; existing linked rows on instances are not deleted by a seed change alone.
- **Visa** (`RequirePersonVisa`) stays visible when the flag is on. On invitation-related profiles (`ProduceInvitation` / May produce Invitation) the Visa Linked Record is **optional**: empty is allowed on Save/Join, same pattern as Address 2. Today that is **Çakylyk Almak** (`get_invitation`); other invitation profiles already hide Visa. Extension, cancel-visa, and registration keep Visa required.
- **Salary** (`RequirePersonSalary`) and **Medical** (`RequirePersonMedical`) are **off** on every Calik profile. Linked Records and the Person data wizard step hide those rows. Existing linked salary/medical rows on instances are not deleted by this seed change alone.
- **Work permit item** (`RequirePersonWorkPermitItem`) is **off** on **Çakylyk we Iş Rugsatnamasyny Almak** (`get_invitation_wp`). May produce Work permit stays on. Extension, cancel-WP, and according-to-WP templates still link the existing item.
- Address of residence is a **single** seed flag (`RequirePersonAddressOfResidence`) plus `PersonAddressOfResidenceMaxCount` (1 or 2). Case summary Address 1 / Address 2 Use fields remain in [`APPLICATION_PROFILE_CASE_FIELDS.md`](APPLICATION_PROFILE_CASE_FIELDS.md) (`RequireAddress1` / `RequireAddress2`).
- Among cancellation profiles, only **Wizany Ýatyrmak** (`cancel_visa`) shows the address on Linked Records. It reuses the person's saved address (`SyncPersonSavedDetails`). Case summary Address 1 stays off.
- **Çakylygy üýtgetmek** (`change_invitation`) shows Address 1 and Address 2 on Linked Records. Address 1 is required and reuses the person's saved address. Address 2 is optional. Case summary Address 1 and Address 2 stay off. Requested border zone also shows on the linked person. `Ýok` counts as filled. An empty zone stays missing. Case `RequireBorderZone` stays off.
- Case / Results & fields Use visibility stays in [`APPLICATION_PROFILE_CASE_FIELDS.md`](APPLICATION_PROFILE_CASE_FIELDS.md).
- Progress timeline steps stay in [`APPLICATION_PROFILE_PROGRESS_STEPS.md`](APPLICATION_PROFILE_PROGRESS_STEPS.md).

