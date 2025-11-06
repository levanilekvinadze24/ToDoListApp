using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TodoListApp.Services.Database.Migrations
{
    public partial class AddTaskAssignee : Migration
    {
        private static readonly string[] Columns = new[] { "TodoListId", "IsCompleted" };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            _ = migrationBuilder.DropIndex(
                name: "IX_Tasks_TodoListId",
                table: "Tasks");

            _ = migrationBuilder.CreateIndex(
                name: "IX_Tasks_DueUtc",
                table: "Tasks",
                column: "DueUtc");

            _ = migrationBuilder.CreateIndex(
                name: "IX_Tasks_IsCompleted",
                table: "Tasks",
                column: "IsCompleted");

            _ = migrationBuilder.CreateIndex(
                name: "IX_Tasks_TodoListId_IsCompleted",
                table: "Tasks",
                columns: Columns);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            _ = migrationBuilder.DropIndex(
                name: "IX_Tasks_DueUtc",
                table: "Tasks");

            _ = migrationBuilder.DropIndex(
                name: "IX_Tasks_IsCompleted",
                table: "Tasks");

            _ = migrationBuilder.DropIndex(
                name: "IX_Tasks_TodoListId_IsCompleted",
                table: "Tasks");

            _ = migrationBuilder.CreateIndex(
                name: "IX_Tasks_TodoListId",
                table: "Tasks",
                column: "TodoListId");
        }
    }
}
