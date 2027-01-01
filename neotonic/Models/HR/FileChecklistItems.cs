namespace neotonic.Models.HR
{
    public record FileChecklistItem(int Number, string TextAr, string TextEn);

    // Items of form HR/S08/F10 (issue 01, 1/6/2025)
    public static class FileChecklistItems
    {
        public static readonly IReadOnlyList<FileChecklistItem> All = new List<FileChecklistItem>
        {
            new(1, "صورة عن البطاقة الشخصية",
                   "Copy of the personal ID card"),
            new(2, "صورة عن الهوية",
                   "Copy of the identity document"),
            new(3, "عدد 2 صور شخصية",
                   "2 personal photos"),
            new(4, "صورة عن شهادة خبرة",
                   "Copy of an experience certificate"),
            new(5, "صورة مصدقة عن آخر شهادة تعليمية",
                   "Certified copy of the latest educational certificate"),
            new(6, "تقرير طبي",
                   "Medical report")
        };
    }
}