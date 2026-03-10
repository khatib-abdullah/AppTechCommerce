using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppTechCommerce.Migrations
{
    /// <inheritdoc />
    public partial class AddProductNameTrigramIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""IX_AppProducts_Name_Trgm""
                ON ""AppProducts"" USING GIN (""Name"" gin_trgm_ops);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_AppProducts_Name_Trgm"";");
        }
    }
}
