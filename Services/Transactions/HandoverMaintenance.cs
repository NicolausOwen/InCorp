using Microsoft.EntityFrameworkCore;
using UT_WMSDotnet.Data;
using WMS_UnitedTracors_Blazor.Helpers;

namespace WMS_UnitedTracors_Blazor.Services;

public static class HandoverMaintenance
{
    public static Task<int> AutoConfirmExpiredAsync(ApplicationDbContext context)
    {
        var now = WibHelper.Now;
        var cutoff = now.AddHours(-24);

        return context.Transactions
            .Where(t => t.request_type == "BORROW" &&
                t.status == WorkflowStatuses.WaitingHandoverConfirm &&
                t.updated_at <= cutoff)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(t => t.status, WorkflowStatuses.Approved)
                .SetProperty(t => t.updated_at, now));
    }
}
