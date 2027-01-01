using neotonic.Models;

namespace neotonic.Services
{
    public interface INotificationService
    {
        // Adds to the shared DbContext. Does not SaveChanges — the caller's transaction commits.
        // For type = NotificationKinds.Action, skips creation if an open (!IsDone) notification
        // with the same role/user, RelatedType and RelatedId already exists.
        Task NotifyAsync(string role, string message,
                         NotificationRelatedTypes relatedType, int? relatedId = null,
                         string? userId = null, NotificationKinds type = NotificationKinds.Action,
                         CancellationToken ct = default);

        // Same as NotifyAsync, creating one row per role (e.g. Warehouse and Warehouse Keeper).
        Task NotifyRolesAsync(IEnumerable<string> roles, string message,
                              NotificationRelatedTypes relatedType, int? relatedId = null,
                              NotificationKinds type = NotificationKinds.Action,
                              CancellationToken ct = default);

        // Marks all open Action notifications for (relatedType, relatedId) as done across all roles.
        // Executes immediately via ExecuteUpdateAsync (enlists in the caller's current transaction, if any).
        // Info notifications are never touched by IsDone.
        Task MarkRelatedDoneAsync(NotificationRelatedTypes relatedType, int relatedId,
                                  CancellationToken ct = default);

        // Same as MarkRelatedDoneAsync for a set of RelatedIds.
        Task MarkRelatedDoneForIdsAsync(NotificationRelatedTypes relatedType, IEnumerable<int> relatedIds,
                                        CancellationToken ct = default);

        // Ensures Lab has an open Action notification to create a certificate for the sample
        // if no active certificate covers it yet (deduped per sample). Adds notification rows to context
        // (caller must SaveChanges); closes stale open tasks immediately if a certificate already exists.
        Task NotifySampleNeedsCertificateAsync(int sampleId, CancellationToken ct = default);

        // Closes open sample-certificate Action tasks (DeliverySample, SamplePendingCertificate).
        Task CloseSampleCertificateTasksAsync(int sampleId, CancellationToken ct = default);

        // Closes open Action 'rejected' certificate notifications (CoA + Filling) whose box
        // (Sample.UomId) is covered by the given UOM ids.
        Task CloseRejectedCertificateTasksForBoxesAsync(IEnumerable<int> uomIds,
                                                         CancellationToken ct = default);

        // D1: Ensures Sales has an open Action task (RFQCreated, RelatedId = rfqId) to create a contract
        // review if the RFQ is active and has no active CR. Closes stale open tasks otherwise.
        Task NotifyRfqNeedsContractReviewAsync(int rfqId, CancellationToken ct = default);

        // D2 (Option B): Ensures Lab + QA have an open Action task (ContractReviewCreated, RelatedId = CR.Id)
        // to take a supplier sample if the CR is active and has no active Supplier sample.
        Task NotifySupplierSampleNeededAsync(int contractReviewId, CancellationToken ct = default);

        // D3: Ensures Sales + Manager have an open Action task (PurchaseOrderReadyToCreate, RelatedId = CR.Id)
        // when a qualifying active certificate exists for the CR and no active non-cancelled PO exists.
        // Closes stale open tasks otherwise. Never notifies Accounting.
        Task NotifyPurchaseOrderReadyAsync(int contractReviewId, CancellationToken ct = default);

        // D7: Closes prior open approval Actions for (relatedType, relatedId) and notifies the approver
        // roles for newStatus: 2 = Technical -> Technical; 3 = Establishment_Manager -> Manager + Admin.
        // Other statuses (1 = New, 4 = Finished) only close prior open approval tasks.
        Task NotifyApprovalStageAsync(NotificationRelatedTypes relatedType, int relatedId,
                                      string number, int newStatus,
                                      string docNameEn, string docNameAr,
                                      CancellationToken ct = default);
    }
}
