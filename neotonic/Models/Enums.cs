// Models/Enums.cs  (CHANGED)
// Added: AnalysisResults.Pending = 0, InventoryZones, UOMKinds, LocationKinds.
// Everything else untouched.
using System.ComponentModel;

namespace neotonic.Models
{
    public enum RFQStatus
    {
        [Description("جديد|New")] New = 1,
        [Description("القسم الفني|technical")] Technical = 2,
        [Description("مدير المنشأة|Establishment Manager")] Establishment_Manager = 3,
        [Description("منتهي|Finished")] Finished = 4
    }
    public enum CRStatus
    {
        [Description("جديد|New")] New = 1,
        [Description("القسم الفني|technical")] Technical = 2,
        [Description("مدير المنشأة|Establishment Manager")] Establishment_Manager = 3,
        [Description("منتهي|Finished")] Finished = 4
    }
    public enum AnnualStatuses
    {
        [Description("جديد|New")] New = 1,
        [Description("القسم الفني|technical")] Technical = 2,
        [Description("مدير المنشأة|Establishment Manager")] Establishment_Manager = 3,
        [Description("منتهي|Finished")] Finished = 4
    }
    public enum CleaningTypes
    {
        [Description("قسم|Department")] Department = 1,
        [Description("ميزان|Scale")] Scale = 2,
        [Description("الة|Machine")] Machine = 3,
        [Description("ملابس|Clothe")] Clothe = 4
    }
    public enum ConnectionMethods
    {
        [Description("مباشر|Direct")] Direct = 1,
        [Description("ايميل|Email")] Email = 2,
        [Description("هاتف|Phone")] Phone = 3,
        [Description("صديق|Friend")] Friend = 4
    }
    public enum AnalysisResults
    {
        // 0 = not yet decided. The result is only ever set via the admin result route.
        [Description("معلق|Pending")] Pending = 0,
        [Description("مقبول|Accepted")] Accepted = 1,
        [Description("مرفوض|Rejected")] Rejected = 2
    }
    public enum POStatus
    {
        [Description("معلق|Pending")] Pending = 0,
        [Description("معتمد|Approved")] Approved = 1,
        [Description("ملغي|Cancelled")] Cancelled = 2
    }
    public enum MemoType
    {
        [Description("صادر|Out")] Out = -1,
        [Description("وارد|In")] In = 1
    }
    public enum WorkStatus
    {
        [Description("معلق|Pending")] Pending = 0,
        [Description("قيد التنفيذ|In Progress")] In_Progress = 1,
        [Description("مكتمل|Completed")] Completed = 2,
        [Description("ملغي|Cancelled")] Cancelled = 3
    }
    public enum TransferOrderStatuses
    {
        [Description("جديد|New")] New = 0,
        [Description("تم|Done")] Done = 1,
        [Description("منفذ|Executed")] Executed = 2,
        [Description("ملغي|Cancelled")] Cancelled = 3
    }
    public enum StockMoveTypes
    {
        [Description("نقل|Move")] Move = 1,
        [Description("تقسيم|Split")] Split = 2,
        [Description("نقل يدوي|Manual")] Manual = 3,
    
    }
    public enum StockMoveSources
    {
        [Description("بدون|None")] None = 0,
        [Description("أمر نقل|Transfer order")] TransferOrder = 1,
        [Description("شهادة تحليل|Certificate of analysis")] CertificateOfAnalysis = 2,
        [Description("خطوة تحضير|Preparing step")] PreparingStep = 3,
        [Description("خطوة تصنيع|Manufacturing step")] ManufacturingStep = 4,
        [Description("أمر تعبئة|Filling order")] FillingOrder = 5,
        [Description("أمر قبول|Accepting order")] AcceptingOrder = 6,
        [Description("أمر حجر|Quarantine order")] QuarantineOrder = 7,
        [Description("شهادة تعبئة|Filling certificate")] FillingCertificate = 8,
    }
    public enum SampleTypes
    {
        [Description("مورد|Supplier")] Supplier = 1,
        [Description("استلام|Delivery")] Delivery = 2,
        [Description("تحضير|Preparing")] Preparing = 3,
        [Description("تصنيع|Manufacturing")] Manufacturing = 4,
        [Description("رواسب|Sedimentary")] Sedimentary = 5
    }

    // ---- inventory ----

    // The three zones every real inventory has. No zone for virtual locations.
    public enum InventoryZones
    {
        [Description("حجر|Quarantine")] Quarantine = 1,
        [Description("مقبول|Accepted")] Accepted = 2,
        [Description("مرفوض|Rejected")] Rejected = 3
    }

    // Real location with zones + shelves, or a virtual sink/source.
    public enum LocationKinds
    {
        [Description("مخزون|Inventory")] Inventory = 1,
        [Description("وهمي|Virtual")] Virtual = 2,
        [Description("مؤقت|Transient")] Transient = 3
    }

    // One UOM table serves both material boxes and product boxes.
    public enum UOMKinds
    {
        [Description("مادة|Material")] Material = 1,
        [Description("منتج|Product")] Product = 2
    }
    public enum NotificationKinds
    {
        [Description("معلومة|Info")] Info = 1,
        [Description("إجراء مطلوب|Action")] Action = 2
    }
    public enum NotificationRelatedTypes
    {
        DeliverySample = 1,
        CertificatePendingResult = 2,
        CertificateRejected = 3,
        BoxNeedsPutAway = 4,

        PreparingOrderDone = 10,
        ReleaseOrderDone = 11,
        ScrapOrderDone = 12,
        SupplierReturnOrderDone = 13,
        CustomerReturnOrderDone = 14,
        AcceptingOrderDone = 15,
        QuarantineOrderDone = 16,
        MemoOutDone = 17,

        RFQCreated = 20,
        ContractReviewCreated = 21,
        PurchaseOrderCreated = 22,
        AnnualPlanCreated = 23,
       [Description("صيانة مجدولة|Maintenance scheduled")]
        MaintenanceScheduled = 30,

        // Production <-> Warehouse handoffs
        ReleaseOrdersNeedLines = 40,
        ManufacturingOrderReadyToStart = 41,
        FillingOrderReadyToStart = 42,
        ManufacturingStepReady = 43,
        PreparingStepReady = 44,
        ManufacturingOrderOutputInQuarantine = 45,
        FillingOrderOutputInQuarantine = 46,

        // Samples, Lab certificates & Put-away
        SamplePendingCertificate = 50,
        FillingCertificatePendingResult = 51,
        ManufacturingCertificatePendingResult = 52,
        FillingCertificateRejected = 53,
        ManufacturingCertificateRejected = 54,

        // Procurement & Approvals (Phase D)
        PurchaseOrderReadyToCreate = 55,
        RFQApprovalPending = 56,
        CRApprovalPending = 57,
        PurchaseOrderApproved = 58,
        MemoInNeedsDetails = 59,

        // Maintenance & Technical Work Orders (Phase E)
        TechnicalWorkOrderCreated = 60,
        TechnicalWorkOrderReceived = 61,
        CleaningRequestCreated = 62
    }
    public enum PreparingSteps
    {
        [Description("الغسل|Washing")] Washing = 1,
        [Description("التنقية|Purification")] Purification = 2,
        [Description("التعقيم|Sterilization")] Sterilization = 3,
        [Description("التجفيف|Drying")] Drying = 4
    }
    public enum JobNatures
    {
        [Description("كهربائي|Electrical")] Electrical = 1,
        [Description("ميكانيكي|Mechanical")] Mechanical = 2,
        [Description("قطع غيار|Spare Parts")] SpareParts = 3,
        [Description("أخرى|Other")] Other = 4
    }

    public enum RepairNatures
    {
        [Description("صيانة|Maintenance")] Maintenance = 1,
        [Description("إصلاح|Fixing")] Fixing = 2,
        [Description("تعديل|Modifying")] Modifying = 3,
        [Description("تركيب|Installing")] Installing = 4
    }

    public enum FixTypes
    {
        [Description("إصلاح داخلي|Internal Fix")] Internal = 1,
        [Description("إصلاح خارجي|External Fix")] External = 2
    }

    public enum TechnicalWorkOrderStatuses
    {
        [Description("جديد|New")] New = 1,
        [Description("مستلم|Received")] Received = 2,
        [Description("مكتمل|Completed")] Completed = 3,
        [Description("ملغي|Cancelled")] Cancelled = 4
    }

    public enum SparePartStatuses
    {
        [Description("جديد|New")] New = 1,
        [Description("مستخدم|Used")] Used = 2,
        [Description("مستبدل|Replaced")] Replaced = 3,
        [Description("تالف|Damaged")] Damaged = 4
    }
    public enum MaintenanceScheduleStatuses
    {
        [Description("مسودة|Draft")] Draft = 1,
        [Description("نشط|Active")] Active = 2,
        [Description("مؤرشف|Archived")] Archived = 3
    }
    public enum ManufacturingOrderStatuses
    {
        [Description("جديد|New")] New = 1,
        [Description("تم|Done")] Done = 2,
        [Description("قيد التنفيذ|In Progress")] InProgress = 3,
        [Description("منفذ|Executed")] Executed = 4,
        [Description("ملغي|Cancelled")] Cancelled = 5
    }
    public enum ProductKinds
    {
        [Description("مخزن|Storage")] Storage = 1,
        [Description("قابل للبيع|Sellable")] Sellable = 2
    }

    public enum FillingOrderStatuses
    {
        [Description("جديد|New")] New = 1,
        [Description("تم|Done")] Done = 2,
        [Description("قيد التنفيذ|In Progress")] InProgress = 3,
        [Description("منفذ|Executed")] Executed = 4,
        [Description("ملغي|Cancelled")] Cancelled = 5
    }
    public enum AcceptingOrderStatuses
    {
        [Description("جديد|New")] New = 1,
        [Description("تم|Done")] Done = 2,
        [Description("منفذ|Executed")] Executed = 3
    }
    public enum MemoOutStatuses
    {
        [Description("جديد|New")] New = 1,
        [Description("تم|Done")] Done = 2,
        [Description("منفذ|Executed")] Executed = 3
    }
    public enum QuarantineOrderStatuses
    {
        [Description("جديد|New")] New = 1,
        [Description("تم|Done")] Done = 2,
        [Description("منفذ|Executed")] Executed = 3
    }
    public enum NumberingEntities
    {
        ManufacturingOrder = 1,
        FillingOrder = 2,
        ReleaseOrder = 3,
        AcceptingOrder = 4,
        QuarantineOrder = 5,
        MemoOut = 6,
        MemoRWIn = 7,
        TechnicalWorkOrder = 8,
        ManufacturingCertificate = 9,
        PreparingOrder = 10,
        ScrapOrder = 11,
        SupplierReturnOrder = 12,
        AnnualPlan = 13,
        RFQ = 14,
        ContractReview = 15,
        PurchaseOrder = 16,
        CertificateOfAnalysis = 17,
        ScaleEqualization = 18,
        CleaningRequest = 19,
        SampleSupplier = 20,
        CustomerReturnOrder = 21,
        SampleManufacturing = 22,   // ← new
        SampleSedimentary = 23,
    }
}