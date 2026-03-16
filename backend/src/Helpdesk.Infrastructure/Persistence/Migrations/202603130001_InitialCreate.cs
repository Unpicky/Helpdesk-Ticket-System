using System;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Helpdesk.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HelpdeskDbContext))]
[Migration("202603130001_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "categories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_categories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                PasswordHash = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                Role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "tickets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                Priority = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                RequesterId = table.Column<Guid>(type: "uuid", nullable: false),
                AssignedAgentId = table.Column<Guid>(type: "uuid", nullable: true),
                FirstResponseDueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ResolutionDueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                FirstRespondedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_tickets", x => x.Id);
                table.ForeignKey(
                    name: "FK_tickets_categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_tickets_users_AssignedAgentId",
                    column: x => x.AssignedAgentId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_tickets_users_RequesterId",
                    column: x => x.RequesterId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "attachments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TicketId = table.Column<Guid>(type: "uuid", nullable: false),
                FilePath = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                UploadedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_attachments", x => x.Id);
                table.ForeignKey(
                    name: "FK_attachments_tickets_TicketId",
                    column: x => x.TicketId,
                    principalTable: "tickets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "comments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TicketId = table.Column<Guid>(type: "uuid", nullable: false),
                AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                Message = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_comments", x => x.Id);
                table.ForeignKey(
                    name: "FK_comments_tickets_TicketId",
                    column: x => x.TicketId,
                    principalTable: "tickets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_comments_users_AuthorId",
                    column: x => x.AuthorId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "categories",
            columns: new[] { "Id", "CreatedAt", "Name" },
            columnTypes: new[] { "uuid", "timestamp with time zone", "character varying(100)" },
            values: new object[,]
            {
                { new Guid("16fd2706-8baf-433b-82eb-8c7fada847da"), new DateTimeOffset(new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc)), "IT Support" },
                { new Guid("6d6f9e20-64c1-4a97-b0c3-f845f40a2da0"), new DateTimeOffset(new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc)), "Software" },
                { new Guid("d4e7f7f0-d77b-4ca7-b7b7-49835283cd8a"), new DateTimeOffset(new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc)), "Hardware" },
                { new Guid("8fb2450b-29cb-451f-b35d-19f74e4b8a89"), new DateTimeOffset(new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc)), "Access Request" },
                { new Guid("2c1b5dc3-4b17-4c63-92c3-31b2f43f9f2e"), new DateTimeOffset(new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc)), "Other" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_attachments_TicketId",
            table: "attachments",
            column: "TicketId");

        migrationBuilder.CreateIndex(
            name: "IX_categories_Name",
            table: "categories",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_comments_AuthorId",
            table: "comments",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_comments_CreatedAt",
            table: "comments",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_comments_TicketId",
            table: "comments",
            column: "TicketId");

        migrationBuilder.CreateIndex(
            name: "IX_tickets_AssignedAgentId",
            table: "tickets",
            column: "AssignedAgentId");

        migrationBuilder.CreateIndex(
            name: "IX_tickets_CategoryId",
            table: "tickets",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_tickets_CreatedAt",
            table: "tickets",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_tickets_RequesterId",
            table: "tickets",
            column: "RequesterId");

        migrationBuilder.CreateIndex(
            name: "IX_tickets_Status",
            table: "tickets",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_users_Email",
            table: "users",
            column: "Email",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "attachments");

        migrationBuilder.DropTable(
            name: "comments");

        migrationBuilder.DropTable(
            name: "tickets");

        migrationBuilder.DropTable(
            name: "categories");

        migrationBuilder.DropTable(
            name: "users");
    }
}
