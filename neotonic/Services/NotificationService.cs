using Microsoft.EntityFrameworkCore;
using neotonic.Models;

namespace neotonic.Services
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _context;

        public NotificationService(AppDbContext context) => _context = context;

        public async Task NotifyAsync(string role, string message,
                                      NotificationRelatedTypes relatedType, int? relatedId = null,
                                      string? userId = null, NotificationKinds type = NotificationKinds.Action,
                                      CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(role)) return;

            // Never create a duplicate open Action task for the same target.
            if (type == NotificationKinds.Action && relatedId.HasValue
                && await HasOpenActionAsync(role, userId, relatedType, relatedId, ct))
                return;

            _context.Notifications.Add(new Notification
            {
                Role = role,
                UserId = userId,
                Message = message.Length > 1000 ? message[..1000] : message,
                RelatedType = relatedType,
                RelatedId = relatedId,
                Type = type,
                CreatedAt = DateTime.UtcNow,
                IsRead = false,
                ReadAt = null,
                IsDone = false,
                DoneAt = null
            });
        }

        public async Task NotifyRolesAsync(IEnumerable<string> roles, string message,
                                           NotificationRelatedTypes relatedType, int? relatedId = null,
                                           NotificationKinds type = NotificationKinds.Action,
                                           CancellationToken ct = default)
        {
            foreach (var role in roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct())
            {
                await NotifyAsync(role, message, relatedType, relatedId, userId: null, type: type, ct: ct);
            }
        }

        public async Task MarkRelatedDoneAsync(NotificationRelatedTypes relatedType, int relatedId,
                                               CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            await _context.Notifications
                .Where(n => n.Type == NotificationKinds.Action
                            && n.RelatedType == relatedType
                            && n.RelatedId == relatedId
                            && !n.IsDone)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(n => n.IsDone, true)
                    .SetProperty(n => n.DoneAt, now), ct);
        }

        public async Task MarkRelatedDoneForIdsAsync(NotificationRelatedTypes relatedType, IEnumerable<int> relatedIds,
                                                     CancellationToken ct = default)
        {
            var ids = relatedIds.Distinct().ToList();
            if (ids.Count == 0) return;

            var now = DateTime.UtcNow;
            await _context.Notifications
                .Where(n => n.Type == NotificationKinds.Action
                            && n.RelatedType == relatedType
                            && n.RelatedId.HasValue
                            && ids.Contains(n.RelatedId.Value)
                            && !n.IsDone)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(n => n.IsDone, true)
                    .SetProperty(n => n.DoneAt, now), ct);
        }

        public async Task NotifySampleNeedsCertificateAsync(int sampleId, CancellationToken ct = default)
        {
            var sample = await _context.Samples
                .AsNoTracking()
                .Where(s => s.Id == sampleId)
                .Select(s => new { s.Id, s.Number, s.SampleType, s.ContractReviewId, s.ManufacturingOrderId, s.IsActive })
                .FirstOrDefaultAsync(ct);
            if (sample is null || !sample.IsActive)
            {
                await CloseSampleCertificateTasksAsync(sampleId, ct);
                return;
            }

            if (sample.SampleType == SampleTypes.Manufacturing || sample.SampleType == SampleTypes.Sedimentary)
            {
                var hasMCert = await _context.ManufacturingCertificates
                    .AnyAsync(c => c.SampleId == sampleId && c.IsActive, ct);
                if (hasMCert)
                {
                    await MarkRelatedDoneAsync(NotificationRelatedTypes.SamplePendingCertificate, sampleId, ct);
                    return;
                }

                long? moNumber = sample.ManufacturingOrderId.HasValue
                    ? await _context.ManufacturingOrders
                        .Where(m => m.Id == sample.ManufacturingOrderId.Value)
                        .Select(m => (long?)m.Number)
                        .FirstOrDefaultAsync(ct)
                    : null;

                var isSed = sample.SampleType == SampleTypes.Sedimentary;
                var typeEn = isSed ? "Sedimentary" : "Manufacturing";
                var typeAr = isSed ? "الراسبية" : "التصنيع";
                await NotifyAsync(
                    "Lab",
                    $"{typeEn} sample {sample.Number} for MO {moNumber} needs a manufacturing certificate|عينة {typeAr} {sample.Number} لأمر التصنيع {moNumber} تحتاج إلى شهادة تصنيع",
                    NotificationRelatedTypes.SamplePendingCertificate,
                    relatedId: sample.Id,
                    type: NotificationKinds.Action,
                    ct: ct);
                return;
            }

            var hasCoA = await _context.CertificatesOfAnalysis
                .AnyAsync(c => c.SampleId == sampleId && c.IsActive, ct);
            var hasFilling = await _context.FillingCertificates
                .AnyAsync(c => c.SampleId == sampleId && c.IsActive, ct);
            if (hasCoA || hasFilling)
            {
                await CloseSampleCertificateTasksAsync(sampleId, ct);
                return;
            }

            if (sample.SampleType == SampleTypes.Delivery)
            {
                await NotifyAsync(
                    "Lab",
                    $"Sample {sample.Number} is ready; create a certificate|العينة {sample.Number} جاهزة؛ قم بإنشاء شهادة",
                    NotificationRelatedTypes.DeliverySample,
                    relatedId: sample.Id,
                    type: NotificationKinds.Action,
                    ct: ct);
            }
            else if (sample.SampleType == SampleTypes.Supplier)
            {
                var crNumber = sample.ContractReviewId.HasValue
                    ? await _context.ContractReviews
                        .Where(cr => cr.Id == sample.ContractReviewId.Value)
                        .Select(cr => cr.Number)
                        .FirstOrDefaultAsync(ct)
                    : null;
                await NotifyAsync(
                    "Lab",
                    $"Supplier sample {sample.Number} (contract review {crNumber}) needs a certificate (CoA or Filling)|عينة المورد {sample.Number} (مراجعة العقد {crNumber}) تحتاج إلى شهادة (تحليل أو تعبئة)",
                    NotificationRelatedTypes.SamplePendingCertificate,
                    relatedId: sample.Id,
                    type: NotificationKinds.Action,
                    ct: ct);
            }
            else if (sample.SampleType == SampleTypes.Preparing)
            {
                await NotifyAsync(
                    "Lab",
                    $"Preparing sample {sample.Number} needs a certificate|عينة التجهيز {sample.Number} تحتاج إلى شهادة",
                    NotificationRelatedTypes.SamplePendingCertificate,
                    relatedId: sample.Id,
                    type: NotificationKinds.Action,
                    ct: ct);
            }
        }

        public async Task CloseSampleCertificateTasksAsync(int sampleId, CancellationToken ct = default)
        {
            await MarkRelatedDoneAsync(NotificationRelatedTypes.DeliverySample, sampleId, ct);
            await MarkRelatedDoneAsync(NotificationRelatedTypes.SamplePendingCertificate, sampleId, ct);
        }

        public async Task CloseRejectedCertificateTasksForBoxesAsync(IEnumerable<int> uomIds,
                                                                    CancellationToken ct = default)
        {
            var ids = uomIds.Distinct().ToList();
            if (ids.Count == 0) return;

            var coaIds = await _context.CertificatesOfAnalysis
                .Where(c => c.Sample.UomId != null
                            && ids.Contains(c.Sample.UomId.Value)
                            && c.Result == AnalysisResults.Rejected)
                .Select(c => c.Id)
                .Distinct()
                .ToListAsync(ct);
            if (coaIds.Count > 0)
                await MarkRelatedDoneForIdsAsync(NotificationRelatedTypes.CertificateRejected, coaIds, ct);

            var fillingCertIds = await _context.FillingCertificates
                .Where(c => c.MatchSpecifications == false
                            && c.Sample.UomId != null
                            && ids.Contains(c.Sample.UomId.Value))
                .Select(c => c.Id)
                .Distinct()
                .ToListAsync(ct);
            if (fillingCertIds.Count > 0)
                await MarkRelatedDoneForIdsAsync(NotificationRelatedTypes.FillingCertificateRejected, fillingCertIds, ct);
        }

        public async Task NotifyRfqNeedsContractReviewAsync(int rfqId, CancellationToken ct = default)
        {
            var rfq = await _context.RFQs
                .AsNoTracking()
                .Where(r => r.Id == rfqId)
                .Select(r => new { r.Id, r.Number, r.IsActive })
                .FirstOrDefaultAsync(ct);

            if (rfq is null || !rfq.IsActive)
            {
                await MarkRelatedDoneAsync(NotificationRelatedTypes.RFQCreated, rfqId, ct);
                return;
            }

            var hasCr = await _context.ContractReviews
                .AnyAsync(c => c.RFQId == rfqId && c.IsActive, ct);
            if (hasCr)
            {
                await MarkRelatedDoneAsync(NotificationRelatedTypes.RFQCreated, rfqId, ct);
                return;
            }

            await NotifyAsync(
                "Sales",
                $"RFQ {rfq.Number} created; create a contract review|تم إنشاء طلب عرض السعر {rfq.Number}؛ قم بإنشاء مراجعة عقد",
                NotificationRelatedTypes.RFQCreated,
                relatedId: rfq.Id,
                type: NotificationKinds.Action,
                ct: ct);
        }

        public async Task NotifySupplierSampleNeededAsync(int contractReviewId, CancellationToken ct = default)
        {
            var cr = await _context.ContractReviews
                .AsNoTracking()
                .Where(c => c.Id == contractReviewId)
                .Select(c => new { c.Id, c.Number, c.IsActive })
                .FirstOrDefaultAsync(ct);

            if (cr is null || !cr.IsActive)
            {
                await MarkRelatedDoneAsync(NotificationRelatedTypes.ContractReviewCreated, contractReviewId, ct);
                return;
            }

            var hasSupplierSample = await _context.Samples
                .AnyAsync(s => s.ContractReviewId == contractReviewId
                               && s.SampleType == SampleTypes.Supplier
                               && s.IsActive, ct);
            if (hasSupplierSample)
            {
                await MarkRelatedDoneAsync(NotificationRelatedTypes.ContractReviewCreated, contractReviewId, ct);
                return;
            }

            await NotifyRolesAsync(
                new[] { "Lab", "QA" },
                $"Contract review {cr.Number} created; take a supplier sample first|تم إنشاء مراجعة العقد {cr.Number}؛ قم بأخذ عينة مورد أولاً",
                NotificationRelatedTypes.ContractReviewCreated,
                relatedId: cr.Id,
                type: NotificationKinds.Action,
                ct: ct);
        }

        public async Task NotifyPurchaseOrderReadyAsync(int contractReviewId, CancellationToken ct = default)
        {
            var cr = await _context.ContractReviews
                .AsNoTracking()
                .Where(c => c.Id == contractReviewId)
                .Select(c => new
                {
                    c.Id,
                    c.Number,
                    c.IsActive,
                    TypeEn = c.RFQ.Material.MaterialType.NameEn,
                    TypeAr = c.RFQ.Material.MaterialType.NameAr
                })
                .FirstOrDefaultAsync(ct);

            if (cr is null || !cr.IsActive)
            {
                await MarkRelatedDoneAsync(NotificationRelatedTypes.PurchaseOrderReadyToCreate, contractReviewId, ct);
                return;
            }

            var hasActivePo = await _context.PurchaseOrders
                .AnyAsync(p => p.ContractReviewId == contractReviewId
                               && p.IsActive
                               && p.Status != POStatus.Cancelled, ct);
            if (hasActivePo)
            {
                await MarkRelatedDoneAsync(NotificationRelatedTypes.PurchaseOrderReadyToCreate, contractReviewId, ct);
                return;
            }

            // Mirrors PurchaseOrders.Create: FillingCertificate for filling materials, CoA otherwise.
            var isFilling = cr.TypeEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                            || cr.TypeAr.Contains("تعبئة", StringComparison.Ordinal);

            string? certNumber;
            if (isFilling)
            {
                var fcNum = await _context.FillingCertificates
                    .Where(c => c.IsActive && c.Sample.ContractReviewId == contractReviewId)
                    .OrderByDescending(c => c.Id)
                    .Select(c => (long?)c.Number)
                    .FirstOrDefaultAsync(ct);
                certNumber = fcNum?.ToString();
            }
            else
            {
                certNumber = await _context.CertificatesOfAnalysis
                    .Where(c => c.IsActive && c.Sample.ContractReviewId == contractReviewId)
                    .OrderByDescending(c => c.Id)
                    .Select(c => c.Number)
                    .FirstOrDefaultAsync(ct);
            }

            if (certNumber is null)
            {
                await MarkRelatedDoneAsync(NotificationRelatedTypes.PurchaseOrderReadyToCreate, contractReviewId, ct);
                return;
            }

            await NotifyRolesAsync(
                new[] { "Sales", "Manager" },
                $"Certificate {certNumber} ready for contract review {cr.Number}; purchase order can now be created|الشهادة {certNumber} جاهزة لمراجعة العقد {cr.Number}؛ يمكن الآن إنشاء أمر الشراء",
                NotificationRelatedTypes.PurchaseOrderReadyToCreate,
                relatedId: cr.Id,
                type: NotificationKinds.Action,
                ct: ct);
        }

        public async Task NotifyApprovalStageAsync(NotificationRelatedTypes relatedType,
                                                  int relatedId,
                                                  string number,
                                                  int newStatus,
                                                  string docNameEn,
                                                  string docNameAr,
                                                  CancellationToken ct = default)
        {
            await MarkRelatedDoneAsync(relatedType, relatedId, ct);

            if (newStatus == 2) // Technical
            {
                await NotifyAsync(
                    "Technical",
                    $"{docNameEn} {number} is at the Technical review stage; review and approve it|{docNameAr} {number} في مرحلة مراجعة القسم الفني؛ يرجى مراجعته واعتماده",
                    relatedType,
                    relatedId: relatedId,
                    type: NotificationKinds.Action,
                    ct: ct);
            }
            else if (newStatus == 3) // Establishment_Manager
            {
                await NotifyRolesAsync(
                    new[] { "Manager", "Admin" },
                    $"{docNameEn} {number} is at the Establishment Manager approval stage; your approval is needed|{docNameAr} {number} في مرحلة اعتماد مدير المنشأة؛ يلزم اعتمادك",
                    relatedType,
                    relatedId: relatedId,
                    type: NotificationKinds.Action,
                    ct: ct);
            }
        }

        private async Task<bool> HasOpenActionAsync(string role, string? userId,
                                                   NotificationRelatedTypes relatedType, int? relatedId,
                                                   CancellationToken ct)
        {
            var inDb = await _context.Notifications.AnyAsync(n =>
                n.Role == role
                && n.UserId == userId
                && n.RelatedType == relatedType
                && n.RelatedId == relatedId
                && n.Type == NotificationKinds.Action
                && !n.IsDone, ct);
            if (inDb) return true;

            // Also catch rows added earlier in this request but not yet saved.
            return _context.Notifications.Local.Any(n =>
                _context.Entry(n).State == EntityState.Added
                && n.Role == role
                && n.UserId == userId
                && n.RelatedType == relatedType
                && n.RelatedId == relatedId
                && n.Type == NotificationKinds.Action
                && !n.IsDone);
        }
    }
}
