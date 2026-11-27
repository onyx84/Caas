using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Caas.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddContactsAndReadState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ChatRooms",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<string>(
                name: "DirectKey",
                table: "ChatRooms",
                type: "character varying(73)",
                maxLength: 73,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "ChatRooms",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Group"); // every room before this migration is a group room

            migrationBuilder.AddColumn<DateTime>(
                name: "LastReadAt",
                table: "ChatRoomMembers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OrganizationExternalUsers",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationExternalUsers", x => new { x.OrganizationId, x.UserId });
                    table.ForeignKey(
                        name: "FK_OrganizationExternalUsers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrganizationExternalUsers_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChatRooms_DirectKey",
                table: "ChatRooms",
                column: "DirectKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationExternalUsers_UserId",
                table: "OrganizationExternalUsers",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrganizationExternalUsers");

            migrationBuilder.DropIndex(
                name: "IX_ChatRooms_DirectKey",
                table: "ChatRooms");

            migrationBuilder.DropColumn(
                name: "DirectKey",
                table: "ChatRooms");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "ChatRooms");

            migrationBuilder.DropColumn(
                name: "LastReadAt",
                table: "ChatRoomMembers");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ChatRooms",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);
        }
    }
}
