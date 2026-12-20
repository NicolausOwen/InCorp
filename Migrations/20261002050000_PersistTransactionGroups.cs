using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS_UnitedTracors_Blazor.Migrations
{
    public partial class PersistTransactionGroups : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "group_id",
                table: "transactions",
                type: "varchar(32)",
                maxLength: 32,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            // Preserve the exact legacy minute-based MD5 IDs, including existing receipt URLs.
            // Historical checkouts already merged by this formula cannot be reconstructed here.
            migrationBuilder.Sql(@"
                UPDATE `transactions`
                SET `group_id` = LOWER(MD5(CONCAT(
                    DATE_FORMAT(`created_at`, '%Y-%m-%d %H:%i'), '_',
                    `requester_id`, '_', COALESCE(`applicant_name`, ''), '_',
                    COALESCE(`request_type`, ''))));");

            migrationBuilder.AlterColumn<string>(
                name: "group_id",
                table: "transactions",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_transactions_group_id",
                table: "transactions",
                column: "group_id");

            // Older deployments created this table outside EF. Adopt it without replacing tokens.
            migrationBuilder.Sql(@"
                CREATE TABLE IF NOT EXISTS `password_reset_tokens` (
                    `Id` int NOT NULL AUTO_INCREMENT,
                    `Email` varchar(255) NOT NULL,
                    `Token` varchar(64) NOT NULL,
                    `Expiration` datetime(6) NOT NULL,
                    `IsUsed` tinyint(1) NOT NULL,
                    `CreatedAt` datetime(6) NOT NULL,
                    PRIMARY KEY (`Id`),
                    KEY `IX_password_reset_tokens_Email` (`Email`),
                    KEY `IX_password_reset_tokens_Token` (`Token`)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_transactions_group_id", table: "transactions");
            migrationBuilder.DropColumn(name: "group_id", table: "transactions");
            // Keep password_reset_tokens: it may predate this migration and contain live tokens.
        }
    }
}
