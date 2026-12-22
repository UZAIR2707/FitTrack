using FitTrack.Web.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FitTrack.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261219000000_AddWorkoutLogs")]
public partial class AddWorkoutLogs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "WorkoutLogs",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                WorkoutDate = table.Column<DateTime>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkoutLogs", x => x.Id);
                table.ForeignKey("FK_WorkoutLogs_AspNetUsers_UserId", x => x.UserId,
                    "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WorkoutLogExercises",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                WorkoutLogId = table.Column<int>(type: "int", nullable: false),
                ExerciseId = table.Column<int>(type: "int", nullable: true),
                SourceExerciseId = table.Column<int>(type: "int", nullable: false),
                ExerciseName = table.Column<string>(type: "nvarchar(100)", nullable: false),
                MuscleGroup = table.Column<string>(type: "nvarchar(50)", nullable: false),
                Position = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkoutLogExercises", x => x.Id);
                table.ForeignKey("FK_WorkoutLogExercises_WorkoutLogs_WorkoutLogId", x => x.WorkoutLogId,
                    "WorkoutLogs", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_WorkoutLogExercises_Exercises_ExerciseId", x => x.ExerciseId,
                    "Exercises", "Id", onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "WorkoutSets",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                WorkoutLogExerciseId = table.Column<int>(type: "int", nullable: false),
                SetNumber = table.Column<int>(type: "int", nullable: false),
                WeightKg = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                Repetitions = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkoutSets", x => x.Id);
                table.ForeignKey("FK_WorkoutSets_WorkoutLogExercises_WorkoutLogExerciseId", x => x.WorkoutLogExerciseId,
                    "WorkoutLogExercises", "Id", onDelete: ReferentialAction.Cascade);
                table.CheckConstraint("CK_WorkoutSets_WeightKg", "[WeightKg] >= 0 AND [WeightKg] <= 10000");
                table.CheckConstraint("CK_WorkoutSets_Repetitions", "[Repetitions] >= 1 AND [Repetitions] <= 10000");
            });

        migrationBuilder.CreateIndex("IX_WorkoutLogs_UserId_WorkoutDate", "WorkoutLogs", new[] { "UserId", "WorkoutDate" });
        migrationBuilder.CreateIndex("IX_WorkoutLogExercises_WorkoutLogId_Position", "WorkoutLogExercises", new[] { "WorkoutLogId", "Position" }, unique: true);
        migrationBuilder.CreateIndex("IX_WorkoutLogExercises_ExerciseId", "WorkoutLogExercises", "ExerciseId");
        migrationBuilder.CreateIndex("IX_WorkoutLogExercises_SourceExerciseId", "WorkoutLogExercises", "SourceExerciseId");
        migrationBuilder.CreateIndex("IX_WorkoutSets_WorkoutLogExerciseId_SetNumber", "WorkoutSets", new[] { "WorkoutLogExerciseId", "SetNumber" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("WorkoutSets");
        migrationBuilder.DropTable("WorkoutLogExercises");
        migrationBuilder.DropTable("WorkoutLogs");
    }
}
