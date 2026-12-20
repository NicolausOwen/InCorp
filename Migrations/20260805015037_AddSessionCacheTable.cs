using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS_UnitedTracors_Blazor.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionCacheTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "session_caches",
                columns: table => new
                {
                    Id = table.Column<string>(type: "varchar(449)", maxLength: 449, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Value = table.Column<byte[]>(type: "longblob", nullable: false),
                    ExpiresAtTime = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    SlidingExpirationInSeconds = table.Column<long>(type: "bigint", nullable: true),
                    AbsoluteExpiration = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_caches", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "session_caches");
        }
    }
}
