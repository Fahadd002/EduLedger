using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EduLedger.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedInitialSetupData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Branches",
                columns: new[] { "Id", "Address", "BranchNumber", "Code", "CreatedAt", "IsActive", "Name", "UpdatedAt" },
                values: new object[] { new Guid("a32e38d1-fae4-41c9-b915-859a59f72a01"), null, (short)1, "MAIN", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, "Main Branch", null });

            migrationBuilder.InsertData(
                table: "Courses",
                columns: new[] { "Id", "CreatedAt", "Description", "Fee", "IsActive", "Name", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("a32e38d1-fae4-41c9-b915-859a59f72a02"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Introduction to computer hardware, software, and basic digital skills.", 5000L, true, "Computer Fundamentals", null },
                    { new Guid("a32e38d1-fae4-41c9-b915-859a59f72a03"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Practical skills using common office productivity applications.", 8000L, true, "Office Applications", null }
                });

            migrationBuilder.InsertData(
                table: "TrainingPrograms",
                columns: new[] { "Id", "CreatedAt", "Description", "EndDate", "IsActive", "Name", "StartDate", "UpdatedAt" },
                values: new object[] { new Guid("a32e38d1-fae4-41c9-b915-859a59f72a04"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "A foundation program in computer and office application skills.", null, true, "Computer Office Applications", null, null });

            migrationBuilder.InsertData(
                table: "BranchReceiptCounters",
                columns: new[] { "BranchId", "LastIssuedNumber", "UpdatedAt" },
                values: new object[] { new Guid("a32e38d1-fae4-41c9-b915-859a59f72a01"), 0L, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            migrationBuilder.InsertData(
                table: "ProgramCourses",
                columns: new[] { "Id", "CourseId", "CreatedAt", "ProgramId" },
                values: new object[,]
                {
                    { new Guid("a32e38d1-fae4-41c9-b915-859a59f72a05"), new Guid("a32e38d1-fae4-41c9-b915-859a59f72a02"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("a32e38d1-fae4-41c9-b915-859a59f72a04") },
                    { new Guid("a32e38d1-fae4-41c9-b915-859a59f72a06"), new Guid("a32e38d1-fae4-41c9-b915-859a59f72a03"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("a32e38d1-fae4-41c9-b915-859a59f72a04") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "BranchReceiptCounters",
                keyColumn: "BranchId",
                keyValue: new Guid("a32e38d1-fae4-41c9-b915-859a59f72a01"));

            migrationBuilder.DeleteData(
                table: "ProgramCourses",
                keyColumn: "Id",
                keyValue: new Guid("a32e38d1-fae4-41c9-b915-859a59f72a05"));

            migrationBuilder.DeleteData(
                table: "ProgramCourses",
                keyColumn: "Id",
                keyValue: new Guid("a32e38d1-fae4-41c9-b915-859a59f72a06"));

            migrationBuilder.DeleteData(
                table: "Branches",
                keyColumn: "Id",
                keyValue: new Guid("a32e38d1-fae4-41c9-b915-859a59f72a01"));

            migrationBuilder.DeleteData(
                table: "Courses",
                keyColumn: "Id",
                keyValue: new Guid("a32e38d1-fae4-41c9-b915-859a59f72a02"));

            migrationBuilder.DeleteData(
                table: "Courses",
                keyColumn: "Id",
                keyValue: new Guid("a32e38d1-fae4-41c9-b915-859a59f72a03"));

            migrationBuilder.DeleteData(
                table: "TrainingPrograms",
                keyColumn: "Id",
                keyValue: new Guid("a32e38d1-fae4-41c9-b915-859a59f72a04"));
        }
    }
}
