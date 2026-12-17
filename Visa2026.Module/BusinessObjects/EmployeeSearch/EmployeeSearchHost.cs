using System.ComponentModel;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Model;
using DevExpress.Persistent.Base;
using Visa2026.Module.Editors;
using Visa2026.Module.Localization;

namespace Visa2026.Module.BusinessObjects.EmployeeSearch;

/// <summary>
/// Non-persistent shell for Find employees.
/// XAF EF Core requires <see cref="DomainComponentAttribute"/> to register NonPersistentBaseObject hosts
/// (XAF0016); without it CreateObjectSpace uses EF and throws type-not-registered.
/// </summary>
[DomainComponent]
[DefaultClassOptions]
[NavigationItem(false)]
[XafDisplayName(EmployeeSearchViewIds.Caption)]
[ImageName("Action_Search")]
public class EmployeeSearchHost : NonPersistentBaseObject
{
    /// <summary>True on the result-list tab. The criteria tab stays false.</summary>
    [Browsable(false)]
    public bool IsResults { get; set; }

    [VisibleInListView(false)]
    [VisibleInLookupListView(false)]
    [ModelDefault("ShowCaption", "False")]
    [EditorAlias(EmployeeSearchEditorAliases.Search)]
    public string SearchUi { get; set; } = string.Empty;

    public override string ToString() =>
        EmployeeSearchText.Get(IsResults ? "ResultsTitle" : "Title");
}
