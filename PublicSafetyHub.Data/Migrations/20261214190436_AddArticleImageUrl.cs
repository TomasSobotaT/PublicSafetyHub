using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PublicSafetyHub.Data.Migrations;

public partial class AddArticleImageUrl : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ImageUrl",
            table: "Articles",
            type: "text",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ImageUrl",
            table: "Articles");
    }
}
