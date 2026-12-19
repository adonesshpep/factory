using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class Fixingpro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Catch-up: the migration history says these columns exist, but the schema
            // in some environments is missing them. Add them only if absent.

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'products') AND name = N'ProtocolId')
BEGIN
    ALTER TABLE [products] ADD [ProtocolId] INT NULL;
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'products') AND name = N'LotCode')
BEGIN
    ALTER TABLE [products] ADD [LotCode] NVARCHAR(50) NULL;
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'products') AND name = N'ImpurityMaterialId')
BEGIN
    ALTER TABLE [products] ADD [ImpurityMaterialId] INT NULL;
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'products') AND name = N'SedimentaryMaterialId')
BEGIN
    ALTER TABLE [products] ADD [SedimentaryMaterialId] INT NULL;
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_products_protocols_ProtocolId')
BEGIN
    ALTER TABLE [products] ADD CONSTRAINT [FK_products_protocols_ProtocolId]
        FOREIGN KEY ([ProtocolId]) REFERENCES [protocols]([Id]);
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_products_materials_ImpurityMaterialId')
BEGIN
    ALTER TABLE [products] ADD CONSTRAINT [FK_products_materials_ImpurityMaterialId]
        FOREIGN KEY ([ImpurityMaterialId]) REFERENCES [materials]([Id]);
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_products_materials_SedimentaryMaterialId')
BEGIN
    ALTER TABLE [products] ADD CONSTRAINT [FK_products_materials_SedimentaryMaterialId]
        FOREIGN KEY ([SedimentaryMaterialId]) REFERENCES [materials]([Id]);
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_products_ProtocolId' AND object_id = OBJECT_ID(N'products'))
BEGIN
    CREATE INDEX [IX_products_ProtocolId] ON [products]([ProtocolId]);
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_products_ImpurityMaterialId' AND object_id = OBJECT_ID(N'products'))
BEGIN
    CREATE INDEX [IX_products_ImpurityMaterialId] ON [products]([ImpurityMaterialId]);
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_products_SedimentaryMaterialId' AND object_id = OBJECT_ID(N'products'))
BEGIN
    CREATE INDEX [IX_products_SedimentaryMaterialId] ON [products]([SedimentaryMaterialId]);
END
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty: this migration is a one-way catch-up.
            // Rolling it back would drop columns the schema needs.
        }
    }
}
