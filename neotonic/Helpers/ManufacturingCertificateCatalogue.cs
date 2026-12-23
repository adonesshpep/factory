namespace neotonic.Helpers
{
    public record ManufacturingCertificateCatalogueItem(int Code, string NameEn, string NameAr);

    // Seed list for the front's "suggested field names" dropdown.
    // Front may pick from this OR type a custom name (backend accepts any string).
    public static class ManufacturingCertificateCatalogue
    {
        public static readonly IReadOnlyList<ManufacturingCertificateCatalogueItem> All =
            new List<ManufacturingCertificateCatalogueItem>
            {
                new(1,  "Color",               "اللون"),
                new(2,  "Smell",               "الرائحة"),
                new(3,  "Density",             "الكثافة"),
                new(4,  "PH",                  "الحموضة"),
                new(5,  "Refractive Index",    "قرينة الانكسار"),
                new(6,  "Oil Content",         "المحتوى من المادة الزيتية"),
                new(7,  "Fatty Acids",         "الحموض الدسمة"),
                new(8,  "Peroxide Value",      "قرينة البيروكسيد"),
                new(9,  "Saponification Value","قرينة التصبن"),
                new(10, "Iodine Value",        "قرينة اليود"),
                new(11, "Bacterial Count",     "تعداد جرثومي"),
                new(12, "Fungal Count",        "تعداد فطري"),
            };
    }
}