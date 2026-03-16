using System;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Helpdesk.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HelpdeskDbContext))]
[Migration("202603130002_AddSlaSettings")]
public partial class AddSlaSettings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "sla_settings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Priority = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                FirstResponseTargetMinutes = table.Column<int>(type: "integer", nullable: false),
                ResolutionTargetMinutes = table.Column<int>(type: "integer", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sla_settings", x => x.Id);
            });

        migrationBuilder.InsertData(
            table: "sla_settings",
            columns: new[] { "Id", "Priority", "FirstResponseTargetMinutes", "ResolutionTargetMinutes", "UpdatedAt" },
            columnTypes: new[] { "uuid", "character varying(32)", "integer", "integer", "timestamp with time zone" },
            values: new object[,]
            {
                { new Guid("39fa7fcc-8b6d-4608-b53b-047f28524720"), "Low", 480, 4320, new DateTimeOffset(new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc)) },
                { new Guid("f4f92eb8-cf2f-44de-9449-2f6f95b1f949"), "Medium", 240, 2880, new DateTimeOffset(new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc)) },
                { new Guid("12b8a9ce-8ab2-41ac-bf79-95f0d8eb2f5a"), "High", 60, 1440, new DateTimeOffset(new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc)) },
                { new Guid("76f595e2-e019-4f4e-9d4f-a8a3d9abf5d0"), "Critical", 15, 240, new DateTimeOffset(new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc)) }
            });

        migrationBuilder.CreateIndex(
            name: "IX_sla_settings_Priority",
            table: "sla_settings",
            column: "Priority",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "sla_settings");
    }
}
