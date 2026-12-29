#nullable enable

using System.Text;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Field mapping for the shared ŞAHSY KAGYZ form. One Word file per person.
/// Page rules come from the shared Word text in <see cref="TemplateAuthorPromptBuilder"/>.
/// </summary>
public static class SahsyKagyzPrompt
{
    public static void AppendRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("## ŞAHSY KAGYZ fields");
        sb.AppendLine();
        sb.AppendLine("Visa2026 prints **one ŞAHSY KAGYZ for each selected person**. Do not add `{{#ds.rows}}` or `{{/ds.rows}}`.");
        sb.AppendLine();
        sb.AppendLine("The person on this file uses `{{.CODE}}`. The photo is `{{IMAGE:PPH}}`. Company and signatory fields use `{{ds.CODE}}`.");
        sb.AppendLine();
        sb.AppendLine("| Printed place | Sample | Write |");
        sb.AppendLine("| --- | --- | --- |");
        sb.AppendLine("| Photo | portrait | `{{IMAGE:PPH}}` |");
        sb.AppendLine("| Familiýasy, ady, atasynyň ady | Hilmi Erol | `{{.PFN}}` |");
        sb.AppendLine("| Doglan senesi we ýeri | 16.05.1980, TUR, Türkiýe/Üsküdar | `{{.PDBT}}`, `{{.PCBC}}`, `{{.PBPL}}` |");
        sb.AppendLine("| Raýatlygy | TUR | `{{.PNAT}}` |");
        sb.AppendLine("| Pasportyň belgisi, berlen senesi we möhleti | U20352559, 20.06.2018, 20.06.2028 | `{{.PPN}}`, `{{.PPIS}}`, `{{.PPED}}` |");
        sb.AppendLine("| Şahsy belgisi | 11402573788 | `{{.PPIN}}` |");
        sb.AppendLine("| Bilimi, okan ýeri | Ýokary, TUR, Gündogar mediterian uniwersiteti | `{{.EGLV}}`, `{{.EGCC}}`, `{{.EGIN}}` |");
        sb.AppendLine("| Hünäri | elektrik-elektronika inženerçiligi | `{{.EGSP}}` |");
        sb.AppendLine("| Wezipesi | Taslamanyň dolandyryş müdiri | `{{.POSN}}` |");
        sb.AppendLine("| Türkmenistanda öňki işlän ýerleri | Ýok | `{{.PWTM}}` |");
        sb.AppendLine("| Maşgala ýagdaýy | aýaly-Firuza Mine Erol 23.05.1985ý. TUR. | `{{.SKFM}}` |");
        sb.AppendLine("| Daşary ýurtdaky ýaşaýan anyk salgysy | TUR, Tatlısu mah. … | `{{.PFAC}}`, `{{.PFAD}}` |");
        sb.AppendLine("| Company name in the signatory line | «Çalık Enerji …» | `{{ds.ACNAM}}` |");
        sb.AppendLine("| Signatory position | Türkmenistandaky Şahamçasynyň müdiri | `{{ds.ACPOS}}` |");
        sb.AppendLine("| Signatory name | Mehmet ÇIRAK | `{{ds.ACFNM}}` |");
        sb.AppendLine();
        sb.AppendLine("Wezipesi is the person's position. Write `{{.POSN}}`. Do not write `{{.RGEL}}` there.");
        sb.AppendLine();
        sb.AppendLine("Maşgala ýagdaýy is the şahsy kagyz family line. Write `{{.SKFM}}`. Do not write `{{.PVFM}}`.");
        sb.AppendLine();
        sb.AppendLine("Keep the legal sentence, the blank date, **M.Ý.**, and **goly** as printed words.");
        sb.AppendLine();
        sb.AppendLine("Keep every printed label. Replace only the yellow fields.");
        sb.AppendLine();
    }
}
