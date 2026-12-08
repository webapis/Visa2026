using System;
using System.Collections.ObjectModel;
using System.Linq;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class IssuedDocumentLifecycleTests
{
    [Fact]
    public void InvitationItem_IsCancelled_OnlyWhenLinkedCancellationInstanceIsIssued()
    {
        var item = new InvitationItem { ApplicationProfileInstances = new ObservableCollection<ApplicationProfileInstance>() };
        var cancelProfile = new ApplicationProfile { ActionFamily = ApplicationProfileActionFamily.Cancellation };
        var inProcess = new ApplicationProfileInstance
        {
            ApplicationProfile = cancelProfile,
            LatestPrimaryStateCode = ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
        };
        item.ApplicationProfileInstances.Add(inProcess);

        Assert.False(IssuedDocumentLifecycle.IsCancelled(item));

        inProcess.LatestPrimaryStateCode = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        Assert.True(IssuedDocumentLifecycle.IsCancelled(item));
    }

    [Fact]
    public void InvitationItem_CancelledWinsOverChanged()
    {
        var item = new InvitationItem { ApplicationProfileInstances = new ObservableCollection<ApplicationProfileInstance>() };
        item.ApplicationProfileInstances.Add(new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { ActionFamily = ApplicationProfileActionFamily.Cancellation },
            LatestPrimaryStateCode = ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
        });
        item.ApplicationProfileInstances.Add(new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { ActionFamily = ApplicationProfileActionFamily.Change },
            LatestPrimaryStateCode = ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
        });

        Assert.True(IssuedDocumentLifecycle.IsCancelled(item));
        Assert.False(IssuedDocumentLifecycle.IsChanged(item));
    }

    [Fact]
    public void InvitationItem_IsChanged_WhenChangeInstanceIssued_AndNotCancelled()
    {
        var item = new InvitationItem { ApplicationProfileInstances = new ObservableCollection<ApplicationProfileInstance>() };
        var changeProfile = new ApplicationProfile { ActionFamily = ApplicationProfileActionFamily.Change };
        item.ApplicationProfileInstances.Add(new ApplicationProfileInstance
        {
            ApplicationProfile = changeProfile,
            LatestPrimaryStateCode = ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
        });

        Assert.True(IssuedDocumentLifecycle.IsChanged(item));
        Assert.False(IssuedDocumentLifecycle.IsCancelled(item));
    }

    [Fact]
    public void InvitationItem_IsChanged_WhenChangeInstanceHasCoNumber()
    {
        var item = new InvitationItem { ApplicationProfileInstances = new ObservableCollection<ApplicationProfileInstance>() };
        var changeProfile = new ApplicationProfile { ActionFamily = ApplicationProfileActionFamily.Change };
        var change = new ApplicationProfileInstance
        {
            ApplicationProfile = changeProfile,
            LatestPrimaryStateCode = ApplicationProfileInstanceProgressStateCodes.IsBeingPrepared,
        };
        item.ApplicationProfileInstances.Add(change);

        Assert.False(IssuedDocumentLifecycle.IsChanged(item));

        change.LatestPrimaryStateCode = ApplicationProfileInstanceProgressStateCodes.ProcessStarted;
        Assert.True(IssuedDocumentLifecycle.IsChanged(item));
        Assert.False(IssuedDocumentLifecycle.IsCancelled(item));
    }

    [Fact]
    public void InvitationItem_IsUsed_WhenIssuedVisaLinked()
    {
        var item = new InvitationItem();
        Assert.False(IssuedDocumentLifecycle.IsUsed(item));

        item.IssuedVisa = new Visa();
        Assert.True(IssuedDocumentLifecycle.IsUsed(item));
        Assert.True(IssuedDocumentLifecycle.IsClosedOrUsed(item));
    }

    [Fact]
    public void InvitationItem_IsUsed_FalseWhenIssuedVisaNotLoadedAndNoObjectSpace()
    {
        var item = new InvitationItem { ID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa") };

        Assert.False(IssuedDocumentLifecycle.IsUsed(item));
        Assert.False(IssuedDocumentLifecycle.IsInvitationItemUsedById(objectSpace: null, item.ID));
        Assert.Empty(IssuedDocumentLifecycle.LoadUsedInvitationItemIds(objectSpace: null));
        Assert.Empty(IssuedDocumentLifecycle.LoadUsedInvitationItemIds(objectSpace: null, invitationItemIds: []));
        Assert.Empty(IssuedDocumentLifecycle.LoadClosedInvitationItemIds(objectSpace: null));
        Assert.Empty(IssuedDocumentLifecycle.LoadClosedInvitationItemIds(objectSpace: null, invitationItemIds: []));
        Assert.Empty(IssuedDocumentLifecycle.LoadClosedVisaIds(objectSpace: null, visaIds: []));
        Assert.Empty(IssuedDocumentLifecycle.LoadClosedWorkPermitItemIds(objectSpace: null, workPermitItemIds: []));
    }

    [Fact]
    public void WhereVisaNotChanged_KeepsVisaWithoutChangeFamily()
    {
        var visa = new Visa { ApplicationProfileInstances = new ObservableCollection<ApplicationProfileInstance>() };
        Assert.Same(visa, IssuedDocumentLifecycle.WhereVisaNotChanged(new[] { visa }.AsQueryable()).Single());
    }

    [Fact]
    public void WhereWorkPermitItemNotChanged_KeepsItemWithoutChangeFamily()
    {
        var item = new WorkPermitItem { ApplicationProfileInstances = new ObservableCollection<ApplicationProfileInstance>() };
        Assert.Same(item, IssuedDocumentLifecycle.WhereWorkPermitItemNotChanged(new[] { item }.AsQueryable()).Single());
    }

    [Fact]
    public void Visa_IsCancelled_FromSkipNavCancellationInstance()
    {
        var visa = new Visa { ApplicationProfileInstances = new ObservableCollection<ApplicationProfileInstance>() };
        visa.ApplicationProfileInstances.Add(new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { ActionFamily = ApplicationProfileActionFamily.Cancellation },
            LatestPrimaryStateCode = ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
        });

        Assert.True(IssuedDocumentLifecycle.IsCancelled(visa));
        Assert.False(IssuedDocumentLifecycle.IsChanged(visa));
    }
}
