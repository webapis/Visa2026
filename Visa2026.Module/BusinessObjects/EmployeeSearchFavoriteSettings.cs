using System.ComponentModel;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Model;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.Services;

namespace Visa2026.Module.BusinessObjects;

/// <summary>
/// Tenant singleton: shared Find employees favorite criteria, in the officer's drag order.
/// </summary>
[DefaultClassOptions]
[NavigationItem(false)]
[DisplayName("Find employees favorites")]
[ModelDefault("Caption", "Find employees favorites")]
public class EmployeeSearchFavoriteSettings : BaseObject
{
    /// <summary>JSON array of favorite criterion keys, in display order.</summary>
    public virtual string FavoritesJson { get; set; } = "[]";

    public static EmployeeSearchFavoriteSettings? TryGetInstance(IObjectSpace objectSpace) =>
        OrganizationSingletonHelper.TryGet(
            objectSpace, (EmployeeSearchFavoriteSettings _) => "Find employees favorites");

    public static EmployeeSearchFavoriteSettings GetOrCreateInstance(IObjectSpace objectSpace) =>
        TryGetInstance(objectSpace) ?? objectSpace.CreateObject<EmployeeSearchFavoriteSettings>();
}
