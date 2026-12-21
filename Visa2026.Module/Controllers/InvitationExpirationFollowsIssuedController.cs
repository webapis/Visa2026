using System;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Controllers
{
    /// <summary>
    /// On an Invitation detail view, editing Issued Date moves Expiration Date with it
    /// (issued + 3 months - 1 day). Only user edits raise <c>ObjectChanged</c>; loading from the database does not.
    /// </summary>
    public class InvitationExpirationFollowsIssuedController : ObjectViewController<DetailView, Invitation>
    {
        protected override void OnActivated()
        {
            base.OnActivated();
            ObjectSpace.ObjectChanged += ObjectSpace_ObjectChanged;
        }

        protected override void OnDeactivated()
        {
            ObjectSpace.ObjectChanged -= ObjectSpace_ObjectChanged;
            base.OnDeactivated();
        }

        private void ObjectSpace_ObjectChanged(object sender, ObjectChangedEventArgs e)
        {
            if (e.PropertyName != nameof(Invitation.IssuedDate)
                || e.Object is not Invitation invitation
                || !ReferenceEquals(invitation, View.CurrentObject)
                || invitation.IssuedDate == default)
            {
                return;
            }

            var expected = Invitation.ExpirationFromIssued(invitation.IssuedDate);
            if (invitation.ExpirationDate != expected)
            {
                invitation.ExpirationDate = expected;
            }
        }
    }
}