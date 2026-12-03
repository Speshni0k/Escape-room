using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Escape_room.Data.Migrations
{
    /// <inheritdoc />
    public partial class PlayerQuestsAndGame : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Answer",
                table: "Zones",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CompletesRoom",
                table: "Zones",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ConsumesItem",
                table: "Zones",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LockedText",
                table: "Zones",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Options",
                table: "Zones",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StepOrder",
                table: "Zones",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SuccessText",
                table: "Zones",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SwitchTarget",
                table: "Zones",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "MechanismSolved",
                table: "Runs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SequenceProgress",
                table: "Runs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "MechanismCompletesRoom",
                table: "Rooms",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MechanismGivesItemId",
                table: "Rooms",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MechanismText",
                table: "Rooms",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorId",
                table: "Quests",
                type: "character varying(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Quests",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "HiddenReason",
                table: "Quests",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsHidden",
                table: "Quests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Profiles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    UserId1 = table.Column<string>(type: "text", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Profiles", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_Profiles_AspNetUsers_UserId1",
                        column: x => x.UserId1,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Recipes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QuestId = table.Column<int>(type: "integer", nullable: false),
                    ItemAId = table.Column<int>(type: "integer", nullable: false),
                    ItemBId = table.Column<int>(type: "integer", nullable: false),
                    ResultItemId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recipes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Recipes_Items_ItemAId",
                        column: x => x.ItemAId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Recipes_Items_ItemBId",
                        column: x => x.ItemBId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Recipes_Items_ResultItemId",
                        column: x => x.ResultItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Recipes_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Reports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QuestId = table.Column<int>(type: "integer", nullable: false),
                    ReporterId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reports_AspNetUsers_ReporterId",
                        column: x => x.ReporterId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Reports_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RunZoneStates",
                columns: table => new
                {
                    RunId = table.Column<int>(type: "integer", nullable: false),
                    ZoneId = table.Column<int>(type: "integer", nullable: false),
                    IsSolved = table.Column<bool>(type: "boolean", nullable: false),
                    IsOn = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RunZoneStates", x => new { x.RunId, x.ZoneId });
                    table.ForeignKey(
                        name: "FK_RunZoneStates_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RunZoneStates_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_MechanismGivesItemId",
                table: "Rooms",
                column: "MechanismGivesItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Quests_AuthorId",
                table: "Quests",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_Quests_IsPublished_IsHidden_CreatedAt",
                table: "Quests",
                columns: new[] { "IsPublished", "IsHidden", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Profiles_NormalizedName",
                table: "Profiles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Profiles_UserId1",
                table: "Profiles",
                column: "UserId1");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_ItemAId",
                table: "Recipes",
                column: "ItemAId");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_ItemBId",
                table: "Recipes",
                column: "ItemBId");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_QuestId",
                table: "Recipes",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_ResultItemId",
                table: "Recipes",
                column: "ResultItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_QuestId_ReporterId",
                table: "Reports",
                columns: new[] { "QuestId", "ReporterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reports_ReporterId",
                table: "Reports",
                column: "ReporterId");

            migrationBuilder.CreateIndex(
                name: "IX_RunZoneStates_ZoneId",
                table: "RunZoneStates",
                column: "ZoneId");

            migrationBuilder.AddForeignKey(
                name: "FK_Quests_AspNetUsers_AuthorId",
                table: "Quests",
                column: "AuthorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Rooms_Items_MechanismGivesItemId",
                table: "Rooms",
                column: "MechanismGivesItemId",
                principalTable: "Items",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Quests_AspNetUsers_AuthorId",
                table: "Quests");

            migrationBuilder.DropForeignKey(
                name: "FK_Rooms_Items_MechanismGivesItemId",
                table: "Rooms");

            migrationBuilder.DropTable(
                name: "Profiles");

            migrationBuilder.DropTable(
                name: "Recipes");

            migrationBuilder.DropTable(
                name: "Reports");

            migrationBuilder.DropTable(
                name: "RunZoneStates");

            migrationBuilder.DropIndex(
                name: "IX_Rooms_MechanismGivesItemId",
                table: "Rooms");

            migrationBuilder.DropIndex(
                name: "IX_Quests_AuthorId",
                table: "Quests");

            migrationBuilder.DropIndex(
                name: "IX_Quests_IsPublished_IsHidden_CreatedAt",
                table: "Quests");

            migrationBuilder.DropColumn(
                name: "CompletesRoom",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "ConsumesItem",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "LockedText",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "Options",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "StepOrder",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "SuccessText",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "SwitchTarget",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "MechanismSolved",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "SequenceProgress",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "MechanismCompletesRoom",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "MechanismGivesItemId",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "MechanismText",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "AuthorId",
                table: "Quests");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Quests");

            migrationBuilder.DropColumn(
                name: "HiddenReason",
                table: "Quests");

            migrationBuilder.DropColumn(
                name: "IsHidden",
                table: "Quests");

            migrationBuilder.AlterColumn<string>(
                name: "Answer",
                table: "Zones",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);
        }
    }
}
