# Application instance ListView — template completeness (2027-01-02)

Stakeholders and officers need to see, on each Application Profile Instance row, how many Word and Excel templates exist against the templates that case is expected to have.

**Status:** Implemented. Instance lists show **Şablonlar**. Left nav **Konfigurasiýa → Şablon taýýarlygy** opens the readiness report. The color legend sits above three tabs: Taýýarlykdaky ýüztutmalar, Ministrlikler bilen ylalaşylýan ýüztutmalar, and Ylalaşyk zerur bolmadyk ýüztutmalar. Each tab shows one list that fills the remaining page height.

## Locked for this set

| Decision | Choice |
|----------|--------|
| Where | Application Profile Instance lists, plus left-nav **Konfigurasiýa → Şablon taýýarlygy**. The three lists are tabs, Taýýarlykdaky ýüztutmalar opens first, and each tab list fills the remaining page height |
| Column | One last column: **Şablonlar** |
| Value | Created / expected and percent, for example `2/4 · 50%` |
| Type | Data type is People, Case, and Case and people. The row shows one overall total |
| Word / Excel | Counted together |
| Expected | A case override wins when that case has its own integer. Empty case override uses the Application Profile integer. Empty profile integer keeps the prompt-slot count: This profile, included Shared, and Clonable. Created still counts only files visible for that case |
| Report columns | **Şablon taýýarlygy** keeps one row per instance and shows the Case fields that decide which This-profile files that case can use. A template with no Case filter stays visible on every instance of its profile, and those Case cells stay empty when the profile does not use that field. Staged shows every field. Via-ministry shows Project and department. Direct shows Migration service, and for Seretmezlik also target application type, Contractor Ministry, and Gurama iber. Empty visibility fields stay empty on the row. Instance lists keep the Şablonlar pill only |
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