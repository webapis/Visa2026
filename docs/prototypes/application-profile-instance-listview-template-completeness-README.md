# Application instance ListView — template completeness (2027-01-02)

Stakeholders and officers need to see, on each Application Profile Instance row, how many Word and Excel templates exist against the templates that case is expected to have.

**Status:** Implemented. Instance lists show **Şablonlar**. Left nav **Şablon taýýarlygy** opens the stacked readiness report (staged, via-ministry, direct) with the same pills and legend.

## Locked for this set

| Decision | Choice |
|----------|--------|
| Where | Application Profile Instance lists, plus left-nav **Şablon taýýarlygy** (staged, via-ministry, direct) |
| Column | One last column: **Şablonlar** |
| Value | Created / expected and percent, for example `2/4 · 50%` |
| Type | Data type is People, Case, and Case and people. The row shows one overall total |
| Word / Excel | Counted together |
| Expected | Each prompt the profile offers for that case: This profile, included Shared, and Clonable. Case filters still apply: Project, ministry, Seretmezlik target type, Contractor Ministry, Gurama iber |
| Shared | BORÇNAMA and ŞAHSY KAGYZ count only when that profile includes them |
| Created | Every active Word or Excel file the case can use. Two Word lists count as two |
| Clonable | A clone saved on that case |
| Over 100% | Allowed, for example `5/4 · 125%` |
| Missing | `0/4 · 0%` means none created |
| Inactive | Inactive and recycled templates do not count |
| Click | Display-only. Row still opens the case workspace |

## Example rows

| Belgisi | Görnüş | Şablonlar |
|---------|--------|-----------|
| 10-2001 | Çakylyk almak | **0/4 · 0%** |
| 10-2002 | Çakylygy ýatyrmak | **2/5 · 40%** |
| 10-2003 | Seretmezlik | **3/3 · 100%** |
| 10-2004 | Wiza we iş rugsady uzaltmak | **8/7 · 114%** |
| 10-1910 | Çakylyk almak | **5/4 · 125%** |

Pill colors: red = none created, amber = incomplete, green = 100%, blue = over 100%.

## Screen

| File | State |
|------|--------|
| [application-profile-instance-listview-template-completeness-preview.html](./application-profile-instance-listview-template-completeness-preview.html) | Staged list, in-process list, and column states |
| [application-profile-instance-listview-template-completeness-prototype.png](./application-profile-instance-listview-template-completeness-prototype.png) | Same mock, captured from the HTML preview |
| [application-profile-instance-listview-template-completeness-staged-prototype.jpg](./application-profile-instance-listview-template-completeness-staged-prototype.jpg) | Staged list mock |
| [application-profile-instance-listview-template-completeness-column-states-prototype.jpg](./application-profile-instance-listview-template-completeness-column-states-prototype.jpg) | Four column states |