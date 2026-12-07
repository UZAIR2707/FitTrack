using FitTrack.Web.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FitTrack.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261208000000_AddWeeklyWorkoutPlans")]
public partial class AddWeeklyWorkoutPlans : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "WorkoutPlanDays",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                DayOfWeek = table.Column<byte>(type: "tinyint", nullable: false),
                IsRestDay = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkoutPlanDays", x => new { x.UserId, x.DayOfWeek });
                table.ForeignKey(
                    name: "FK_WorkoutPlanDays_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WorkoutPlanExercises",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                DayOfWeek = table.Column<byte>(type: "tinyint", nullable: false),
                ExerciseId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey(
                    "PK_WorkoutPlanExercises",
                    x => new { x.UserId, x.DayOfWeek, x.ExerciseId });
                table.ForeignKey(
                    name: "FK_WorkoutPlanExercises_WorkoutPlanDays_UserId_DayOfWeek",
                    columns: x => new { x.UserId, x.DayOfWeek },
                    principalTable: "WorkoutPlanDays",
                    principalColumns: new[] { "UserId", "DayOfWeek" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_WorkoutPlanExercises_Exercises_ExerciseId",
                    column: x => x.ExerciseId,
                    principalTable: "Exercises",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WorkoutPlanExercises_ExerciseId",
            table: "WorkoutPlanExercises",
            column: "ExerciseId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "WorkoutPlanExercises");
        migrationBuilder.DropTable(name: "WorkoutPlanDays");
    }
}
