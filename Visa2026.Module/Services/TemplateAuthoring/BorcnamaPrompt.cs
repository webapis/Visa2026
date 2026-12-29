#nullable enable

using System.Text;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Field mapping for the shared BORÇNAMA undertaking. One Word file per person.
/// One-page form rules come from the shared Word text in <see cref="TemplateAuthorPromptBuilder"/>.
/// </summary>
public static class BorcnamaPrompt
{
    public static void AppendRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("## BORÇNAMA fields");
        sb.AppendLine();
        sb.AppendLine("Visa2026 prints **one BORÇNAMA for each selected person**. Do not add `{{#ds.rows}}` or `{{/ds.rows}}`.");
        sb.AppendLine();
        sb.AppendLine("Company, signatory, and representative fields use `{{ds.CODE}}`. The person on this file uses `{{.CODE}}`.");
        sb.AppendLine();
        sb.AppendLine("| Printed place | Write |");
        sb.AppendLine("| --- | --- |");
        sb.AppendLine("| Company name under the title | `{{ds.ACNAM}}` |");
        sb.AppendLine("| Registration number, date, address, phone | `{{ds.ACTAX}}`, `{{ds.ACRDT}}`, `{{ds.ACADR}}`, `{{ds.ACPHN}}` |");
        sb.AppendLine("| Invited person: full name, date of birth | `{{.PFN}}`, `{{.PDBT}}` |");
        sb.AppendLine("| Company head: full name | `{{ds.CHFN}}` |");
        sb.AppendLine("| Company head passport: number, authority, expiry | `{{ds.CHPN}}`, `{{ds.CHPA}}`, `{{ds.CHPE}}` |");
        sb.AppendLine("| Visa representative: full name | `{{ds.RPFN}}` |");
        sb.AppendLine("| Visa representative passport and phone | `{{ds.RPPN}}`, `{{ds.RPPA}}`, `{{ds.RPPH}}` |");
        sb.AppendLine();
        sb.AppendLine("The line under the title is the company name. Write `{{ds.ACNAM}}` there. Do not write `{{ds.ACADR}}` on that line.");
        sb.AppendLine();
        sb.AppendLine("Keep every printed legal paragraph. Replace only the yellow fields.");
        sb.AppendLine();
        sb.AppendLine("When the same signatory or representative appears again above the signature, write the same placeholder again.");
        sb.AppendLine();
    }
}
